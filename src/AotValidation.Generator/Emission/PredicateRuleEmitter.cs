using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Emission;

/// <summary>
/// Emits zero-closure, AOT-safe static validation checks and helper methods for <c>Must</c> and <c>Custom</c> rules.
/// </summary>
internal static class PredicateRuleEmitter
{
    public static bool IsPredicateRuleKind(RuleKind kind)
        => kind is RuleKind.Must or RuleKind.Custom;

    public static void EmitStaticHelperMethods(StringBuilder sb, ValidatorModel validator)
    {
        var emittedAny = false;
        var ruleIndex = 0;

        EmitStaticHelperMethodsForRules(sb, validator.SafeIdentifier, validator.PropertyRules, ref ruleIndex, ref emittedAny);

        if (emittedAny)
        {
            sb.AppendLine();
        }
    }

    public static void EmitRuleCheck(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        int ruleIndex,
        string failureType,
        string? cascadeStopStmt)
    {
        if (rule.Predicate is not { } pred)
        {
            return;
        }

        if (rule.Kind == RuleKind.Must)
        {
            EmitMustRule(sb, indent, validator, propRule, rule, pred, ruleIndex, failureType, cascadeStopStmt);
        }
        else if (rule.Kind == RuleKind.Custom)
        {
            EmitCustomRule(sb, indent, validator, propRule, pred, ruleIndex, failureType, cascadeStopStmt);
        }
    }

    private static void EmitStaticHelperMethodsForRules(
        StringBuilder sb,
        string safeValidatorId,
        EquatableArray<PropertyRuleModel> propertyRules,
        ref int ruleIndex,
        ref bool emittedAny)
    {
        for (var p = 0; p < propertyRules.Length; p++)
        {
            var propRule = propertyRules[p];
            for (var r = 0; r < propRule.Rules.Length; r++)
            {
                var rule = propRule.Rules[r];
                if (rule.Predicate is { InvocationKind: PredicateInvocationKind.GeneratedStaticHelper } pred)
                {
                    EmitHelperMethod(sb, safeValidatorId, rule.Kind, ruleIndex, pred);
                    emittedAny = true;
                }

                ruleIndex++;
            }

            if (propRule.DependentRules.Length > 0)
            {
                EmitStaticHelperMethodsForRules(sb, safeValidatorId, propRule.DependentRules, ref ruleIndex, ref emittedAny);
            }
        }
    }

    private static void EmitHelperMethod(
        StringBuilder sb,
        string safeValidatorId,
        RuleKind kind,
        int ruleIndex,
        PredicateRuleModel pred)
    {
        var isCustom = kind == RuleKind.Custom;
        var methodName = isCustom
            ? $"__custom_{safeValidatorId}_{ruleIndex}"
            : $"__pred_{safeValidatorId}_{ruleIndex}";
        var returnType = isCustom ? "void" : "bool";

        var paramList = new StringBuilder();
        for (var i = 0; i < pred.ParameterTypes.Length; i++)
        {
            if (i > 0)
            {
                paramList.Append(", ");
            }

            paramList.Append(pred.ParameterTypes[i]);
            paramList.Append(' ');
            paramList.Append(pred.ParameterNames[i]);
        }

        if (pred.IsBlockBody)
        {
            sb.AppendLine($"        private static {returnType} {methodName}({paramList})");
            sb.AppendLine($"            {pred.BodyOrMethodExpression}");
        }
        else
        {
            sb.AppendLine($"        private static {returnType} {methodName}({paramList})");
            sb.AppendLine($"            => {pred.BodyOrMethodExpression};");
        }
    }

    private static void EmitMustRule(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        PredicateRuleModel pred,
        int ruleIndex,
        string failureType,
        string? cascadeStopStmt)
    {
        var propNameLiteral = SymbolDisplay.FormatLiteral(FailureEmitter.GetEffectivePropertyName(propRule), quote: true);
        var displayNameExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, "__prop");
        var defaultMessageExpr = FailureEmitter.HasStaticDisplayName(propRule, out var staticDisplay)
            ? SymbolDisplay.FormatLiteral($"The specified condition was not met for '{staticDisplay}'.", quote: true)
            : $"$\"The specified condition was not met for '{{{displayNameExpr}}}'.\"";
        var placeholders =
            $"new global::System.Collections.Generic.Dictionary<string, object?>(3) {{ [\"PropertyName\"] = {displayNameExpr}, [\"PropertyValue\"] = __prop, [\"PropertyPath\"] = {propNameLiteral} }}";

        var innerIndent = indent + "    ";
        var blockIndent = indent + "        ";

        sb.Append(indent).AppendLine("{");
        sb.Append(innerIndent).AppendLine($"var __prop = {propRule.ValueAccessExpression};");

        if (pred.UsesContext)
        {
            EmitMustWithContext(sb, innerIndent, blockIndent, validator, pred, ruleIndex, propNameLiteral, displayNameExpr, failureType);
            sb.Append(innerIndent).AppendLine("if (!__passed)");
        }
        else
        {
            var passedExpr = FormatMustPassedExpression(validator.SafeIdentifier, pred, ruleIndex);
            sb.Append(innerIndent).AppendLine($"if (!{passedExpr})");
        }

        sb.Append(innerIndent).AppendLine("{");
        FailureEmitter.EmitFailure(sb, blockIndent, validator, propRule, rule, "__prop", defaultMessageExpr, "PredicateValidator", failureType, cascadeStopStatement: cascadeStopStmt, placeholderValuesExpr: placeholders);
        sb.Append(innerIndent).AppendLine("}");
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitMustWithContext(
        StringBuilder sb,
        string innerIndent,
        string blockIndent,
        ValidatorModel validator,
        PredicateRuleModel pred,
        int ruleIndex,
        string propNameLiteral,
        string displayNameExpr,
        string failureType)
    {
        var callee = pred.InvocationKind == PredicateInvocationKind.StaticMethodGroup
            ? pred.BodyOrMethodExpression
            : $"__pred_{validator.SafeIdentifier}_{ruleIndex}";

        sb.Append(innerIndent).AppendLine($"var __ctx = global::AotValidation.Internal.CustomValidationHelpers.RentContext(instance, {propNameLiteral}, {displayNameExpr});");
        sb.Append(innerIndent).AppendLine("bool __passed;");
        sb.Append(innerIndent).AppendLine("try");
        sb.Append(innerIndent).AppendLine("{");
        sb.Append(blockIndent).AppendLine($"__passed = {callee}(instance, __prop, __ctx);");
        sb.Append(innerIndent).AppendLine("}");
        sb.Append(innerIndent).AppendLine("finally");
        sb.Append(innerIndent).AppendLine("{");
        EmitContextReturn(sb, validator.IsBridge, failureType, blockIndent);
        sb.Append(innerIndent).AppendLine("}");
    }

    private static string FormatMustPassedExpression(string safeValidatorId, PredicateRuleModel pred, int ruleIndex)
    {
        return pred.InvocationKind switch
        {
            PredicateInvocationKind.InlineExpression => $"({pred.BodyOrMethodExpression})",
            PredicateInvocationKind.GeneratedStaticHelper => pred.Arity == 1
                ? $"__pred_{safeValidatorId}_{ruleIndex}(__prop)"
                : $"__pred_{safeValidatorId}_{ruleIndex}(instance, __prop)",
            PredicateInvocationKind.StaticMethodGroup => pred.Arity == 1
                ? $"{pred.BodyOrMethodExpression}(__prop)"
                : $"{pred.BodyOrMethodExpression}(instance, __prop)",
            _ => "true",
        };
    }

    private static void EmitCustomRule(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        PredicateRuleModel pred,
        int ruleIndex,
        string failureType,
        string? cascadeStopStmt)
    {
        var effectivePropName = FailureEmitter.GetEffectivePropertyName(propRule);
        var propNameLiteral = SymbolDisplay.FormatLiteral(effectivePropName, quote: true);
        var displayNameExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, "__prop");
        var callee = pred.InvocationKind == PredicateInvocationKind.StaticMethodGroup
            ? pred.BodyOrMethodExpression
            : $"__custom_{validator.SafeIdentifier}_{ruleIndex}";

        var innerIndent = indent + "    ";
        var blockIndent = indent + "        ";

        sb.Append(indent).AppendLine("{");
        if (!string.IsNullOrEmpty(cascadeStopStmt))
        {
            sb.Append(innerIndent).AppendLine("var __customBefore = errors?.Count ?? 0;");
        }

        sb.Append(innerIndent).AppendLine($"var __prop = {propRule.ValueAccessExpression};");
        sb.Append(innerIndent).AppendLine($"var __ctx = global::AotValidation.Internal.CustomValidationHelpers.RentContext(instance, {propNameLiteral}, {displayNameExpr});");
        sb.Append(innerIndent).AppendLine("try");
        sb.Append(innerIndent).AppendLine("{");
        sb.Append(blockIndent).AppendLine($"{callee}(__prop, __ctx);");
        sb.Append(innerIndent).AppendLine("}");
        sb.Append(innerIndent).AppendLine("finally");
        sb.Append(innerIndent).AppendLine("{");
        EmitContextReturn(sb, validator.IsBridge, failureType, blockIndent);
        sb.Append(innerIndent).AppendLine("}");
        if (!string.IsNullOrEmpty(cascadeStopStmt))
        {
            sb.Append(innerIndent).AppendLine($"if ((errors?.Count ?? 0) > __customBefore) {{ {cascadeStopStmt} }}");
        }

        sb.Append(indent).AppendLine("}");
    }

    private static void EmitContextReturn(
        StringBuilder sb,
        bool isBridge,
        string failureType,
        string indent)
    {
        if (!isBridge)
        {
            sb.AppendLine($"{indent}global::AotValidation.Internal.CustomValidationHelpers.ReturnContext(__ctx, ref errors);");
            return;
        }

        sb.AppendLine($"{indent}var __ctxErrors = global::AotValidation.Internal.CustomValidationHelpers.ReturnContextAndTakeErrors(__ctx);");
        sb.AppendLine($"{indent}if (__ctxErrors is not null && __ctxErrors.Count > 0)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    errors ??= new global::System.Collections.Generic.List<{failureType}>(__ctxErrors.Count);");
        sb.AppendLine($"{indent}    for (var __i = 0; __i < __ctxErrors.Count; __i++)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        var __f = __ctxErrors[__i];");
        sb.AppendLine($"{indent}        errors.Add(new {failureType}(__f.PropertyName, __f.ErrorMessage, __f.AttemptedValue) {{ ErrorCode = __f.ErrorCode, CustomState = __f.CustomState, Severity = (global::FluentValidation.Severity)(int)__f.Severity, FormattedMessagePlaceholderValues = __f.FormattedMessagePlaceholderValues }});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}}}");
    }
}
