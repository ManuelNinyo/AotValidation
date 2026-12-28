using System.Text;
using AotValidation.Generator.Models;
using AotValidation.Generator.Parsing;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Emission;

/// <summary>
/// Unified, lazy failure-creation emitter supporting custom messages (<c>MessageFormatter</c>),
/// <c>WithName</c>, <c>OverridePropertyName</c>, <c>WithErrorCode</c>, <c>WithSeverity</c>,
/// <c>WithState</c>, rule-level <c>OnFailure</c>, and global <c>OnFailureCreated</c>.
/// All emitted code executes exclusively inside failure branches (zero allocations on happy path).
/// </summary>
internal static class FailureEmitter
{
    public static string GetEffectivePropertyName(PropertyRuleModel propRule)
    {
        if (propRule.OverridePropertyName is not null)
        {
            return propRule.OverridePropertyName;
        }

        if (string.IsNullOrEmpty(propRule.PropertyName) &&
            propRule.CustomDisplayName is { Kind: OptionExpressionKind.ConstantString } customName)
        {
            return customName.Code;
        }

        return propRule.PropertyName;
    }

    public static string GetDisplayNameExpression(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        string valueExpr)
    {
        if (propRule.CustomDisplayName is null)
        {
            return SymbolDisplay.FormatLiteral(propRule.DisplayName, quote: true);
        }

        if (propRule.CustomDisplayName.Kind == OptionExpressionKind.ConstantString)
        {
            return SymbolDisplay.FormatLiteral(propRule.CustomDisplayName.Code, quote: true);
        }

        return EmitLambdaValueExpression(validator, propRule, propRule.CustomDisplayName, valueExpr);
    }

    public static bool HasStaticDisplayName(PropertyRuleModel propRule, out string displayName)
    {
        if (propRule.CustomDisplayName is null)
        {
            displayName = propRule.DisplayName;
            return true;
        }

        if (propRule.CustomDisplayName.Kind == OptionExpressionKind.ConstantString)
        {
            displayName = propRule.CustomDisplayName.Code;
            return true;
        }

        displayName = string.Empty;
        return false;
    }

    public static void EmitFailure(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string valueExpr,
        string defaultMessageExpr,
        string defaultErrorCode,
        string failureType,
        string? extraFormatArgs = null,
        string? cascadeStopStatement = null,
        string? placeholderValuesExpr = null)
    {
        var effectivePropName = GetEffectivePropertyName(propRule);
        var propNameLiteral = SymbolDisplay.FormatLiteral(effectivePropName, quote: true);
        var errorCode = rule.Options?.CustomErrorCode ?? defaultErrorCode;
        var errorCodeLiteral = SymbolDisplay.FormatLiteral(errorCode, quote: true);
        var messageExpr = BuildMessageExpression(validator, propRule, rule, valueExpr, defaultMessageExpr, extraFormatArgs);
        var severityExpr = BuildSeverityExpression(validator, propRule, rule, valueExpr);
        var stateExpr = BuildStateExpression(validator, propRule, rule, valueExpr);

        var hasOnFailure = rule.Options is { OnFailureCallbacks.Length: > 0 };

        var initializer = new StringBuilder();
        initializer.Append("ErrorCode = ").Append(errorCodeLiteral);
        initializer.Append(", Severity = ").Append(severityExpr);
        if (stateExpr is not null)
        {
            initializer.Append(", CustomState = ").Append(stateExpr);
        }

        if (placeholderValuesExpr is not null)
        {
            initializer.Append(", FormattedMessagePlaceholderValues = ").Append(placeholderValuesExpr);
        }

        var createExpr = $"new {failureType}({propNameLiteral}, {messageExpr}, {valueExpr}) {{ {initializer} }}";

        if (hasOnFailure)
        {
            sb.Append(indent).AppendLine($"var __failure = global::AotValidation.Internal.ValidationHelpers.RecordFailure(ref errors, {createExpr}, {valueExpr});");
            sb.Append(indent).AppendLine("if (__failure is not null)");
            sb.Append(indent).AppendLine("{");
            var innerIndent = indent + "    ";
            foreach (var callback in rule.Options!.OnFailureCallbacks)
            {
                EmitOnFailureCallback(sb, innerIndent, validator, propRule, callback, valueExpr, failureType);
            }

            sb.Append(indent).AppendLine("}");
        }
        else
        {
            sb.Append(indent).AppendLine($"global::AotValidation.Internal.ValidationHelpers.RecordFailure(ref errors, {createExpr}, {valueExpr});");
        }

        if (!string.IsNullOrEmpty(cascadeStopStatement))
        {
            sb.Append(indent).AppendLine(cascadeStopStatement);
        }
    }

    private static string BuildMessageExpression(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string valueExpr,
        string defaultMessageExpr,
        string? extraFormatArgs)
    {
        var customMessage = rule.Options?.CustomMessage;
        if (customMessage is null)
        {
            return defaultMessageExpr;
        }

        if (customMessage.Kind == OptionExpressionKind.ConstantString)
        {
            var templateLiteral = SymbolDisplay.FormatLiteral(customMessage.Code, quote: true);
            if (customMessage.Code.IndexOf('{') < 0)
            {
                return templateLiteral;
            }

            var displayNameExpr = GetDisplayNameExpression(validator, propRule, valueExpr);
            var propertyPathLiteral = SymbolDisplay.FormatLiteral(GetEffectivePropertyName(propRule), quote: true);
            var argsSuffix = string.IsNullOrEmpty(extraFormatArgs) ? string.Empty : $", {extraFormatArgs}";
            return $"global::AotValidation.Internal.ValidationHelpers.FormatMessage({templateLiteral}, {displayNameExpr}, {valueExpr}, {propertyPathLiteral}{argsSuffix})";
        }

        var lambdaExpr = EmitLambdaValueExpression(validator, propRule, customMessage, valueExpr);
        var dynDisplayNameExpr = GetDisplayNameExpression(validator, propRule, valueExpr);
        var dynPropertyPathLiteral = SymbolDisplay.FormatLiteral(GetEffectivePropertyName(propRule), quote: true);
        var dynArgsSuffix = string.IsNullOrEmpty(extraFormatArgs) ? string.Empty : $", {extraFormatArgs}";
        return $"global::AotValidation.Internal.ValidationHelpers.FormatMessage({lambdaExpr}, {dynDisplayNameExpr}, {valueExpr}, {dynPropertyPathLiteral}{dynArgsSuffix})";
    }

    private static string BuildSeverityExpression(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string valueExpr)
    {
        var customSeverity = rule.Options?.CustomSeverity;
        string rawExpr;
        if (customSeverity is null)
        {
            rawExpr = "global::AotValidation.ValidatorOptions.Global.Severity";
        }
        else if (customSeverity.Kind == OptionExpressionKind.ConstantSeverity)
        {
            rawExpr = customSeverity.Code;
        }
        else
        {
            rawExpr = EmitLambdaValueExpression(validator, propRule, customSeverity, valueExpr);
        }

        return validator.IsBridge
            ? $"(global::FluentValidation.Severity)(int)({rawExpr})"
            : rawExpr;
    }

    private static string? BuildStateExpression(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string valueExpr)
    {
        var customState = rule.Options?.CustomState;
        if (customState is null)
        {
            return null;
        }

        return EmitLambdaValueExpression(validator, propRule, customState, valueExpr);
    }

    private static string EmitLambdaValueExpression(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        LambdaExpressionModel lambda,
        string valueExpr)
    {
        if (lambda.Kind == OptionExpressionKind.InlineExpression)
        {
            var replaced = lambda.Code
                .Replace(LambdaQualificationRewriter.InstancePlaceholder, "instance")
                .Replace(LambdaQualificationRewriter.ValuePlaceholder, valueExpr);
            return $"({replaced})";
        }

        var retType = lambda.ReturnTypeFqn ?? "object?";
        if (lambda.ParameterCount == 1)
        {
            var p0 = lambda.Parameter0Name ?? "__p0";
            return $"((global::System.Func<{validator.TargetTypeFullyQualifiedName}, {retType}>)(static ({validator.TargetTypeFullyQualifiedName} {p0}) => {lambda.Code}))(instance)";
        }

        var p0Name = lambda.Parameter0Name ?? "__p0";
        var p1Name = lambda.Parameter1Name ?? "__p1";
        return $"((global::System.Func<{validator.TargetTypeFullyQualifiedName}, {propRule.TypeFullyQualifiedName}, {retType}>)(static ({validator.TargetTypeFullyQualifiedName} {p0Name}, {propRule.TypeFullyQualifiedName} {p1Name}) => {lambda.Code}))(instance, {valueExpr})";
    }

    private static void EmitOnFailureCallback(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        LambdaExpressionModel callback,
        string valueExpr,
        string failureType)
    {
        if (callback.Kind == OptionExpressionKind.InlineExpression)
        {
            var replaced = callback.Code
                .Replace(LambdaQualificationRewriter.InstancePlaceholder, "instance")
                .Replace(LambdaQualificationRewriter.ValuePlaceholder, valueExpr)
                .Replace(LambdaQualificationRewriter.FailurePlaceholder, "__failure");
            sb.Append(indent).Append(replaced).AppendLine(";");
            return;
        }

        if (callback.ParameterCount == 1)
        {
            var p0 = callback.Parameter0Name ?? "__p0";
            sb.Append(indent).AppendLine($"((global::System.Action<{validator.TargetTypeFullyQualifiedName}>)(static ({validator.TargetTypeFullyQualifiedName} {p0}) => {callback.Code}))(instance);");
        }
        else if (callback.ParameterCount == 2)
        {
            var p0 = callback.Parameter0Name ?? "__p0";
            var p1 = callback.Parameter1Name ?? "__p1";
            sb.Append(indent).AppendLine($"((global::System.Action<{validator.TargetTypeFullyQualifiedName}, {propRule.TypeFullyQualifiedName}>)(static ({validator.TargetTypeFullyQualifiedName} {p0}, {propRule.TypeFullyQualifiedName} {p1}) => {callback.Code}))(instance, {valueExpr});");
        }
        else
        {
            var p0 = callback.Parameter0Name ?? "__p0";
            var p1 = callback.Parameter1Name ?? "__p1";
            var p2 = callback.Parameter2Name ?? "__p2";
            sb.Append(indent).AppendLine($"((global::System.Action<{validator.TargetTypeFullyQualifiedName}, {propRule.TypeFullyQualifiedName}, {failureType}>)(static ({validator.TargetTypeFullyQualifiedName} {p0}, {propRule.TypeFullyQualifiedName} {p1}, {failureType} {p2}) => {callback.Code}))(instance, {valueExpr}, __failure);");
        }
    }
}
