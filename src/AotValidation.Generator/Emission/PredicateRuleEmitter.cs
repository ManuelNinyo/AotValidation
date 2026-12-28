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

        for (var p = 0; p < validator.PropertyRules.Length; p++)
        {
            var propRule = validator.PropertyRules[p];
            for (var r = 0; r < propRule.Rules.Length; r++)
            {
                var rule = propRule.Rules[r];
                if (rule.Predicate is { InvocationKind: PredicateInvocationKind.GeneratedStaticHelper } pred)
                {
                    EmitHelperMethod(sb, validator.SafeIdentifier, rule.Kind, ruleIndex, pred);
                    emittedAny = true;
                }

                ruleIndex++;
            }
        }

        if (emittedAny)
        {
            sb.AppendLine();
        }
    }

    public static void EmitRuleCheck(
        StringBuilder sb,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        int ruleIndex,
        string failureType)
    {
        if (rule.Predicate is not { } pred)
        {
            return;
        }

        if (rule.Kind == RuleKind.Must)
        {
            EmitMustRule(sb, validator, propRule, pred, ruleIndex, failureType);
        }
        else if (rule.Kind == RuleKind.Custom)
        {
            EmitCustomRule(sb, validator, propRule, pred, ruleIndex, failureType);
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
        ValidatorModel validator,
        PropertyRuleModel propRule,
        PredicateRuleModel pred,
        int ruleIndex,
        string failureType)
    {
        var propNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var displayNameLiteral = SymbolDisplay.FormatLiteral(propRule.DisplayName, quote: true);
        var defaultMessageLiteral = SymbolDisplay.FormatLiteral(
            $"The specified condition was not met for '{propRule.DisplayName}'.",
            quote: true);

        sb.AppendLine("            {");
        sb.AppendLine($"                var __prop = {propRule.ValueAccessExpression};");

        if (pred.UsesContext)
        {
            var callee = pred.InvocationKind == PredicateInvocationKind.StaticMethodGroup
                ? pred.BodyOrMethodExpression
                : $"__pred_{validator.SafeIdentifier}_{ruleIndex}";

            sb.AppendLine($"                var __ctx = global::AotValidation.Internal.CustomValidationHelpers.RentContext(instance, {propNameLiteral}, {displayNameLiteral});");
            sb.AppendLine("                bool __passed;");
            sb.AppendLine("                try");
            sb.AppendLine("                {");
            sb.AppendLine($"                    __passed = {callee}(instance, __prop, __ctx);");
            sb.AppendLine("                }");
            sb.AppendLine("                finally");
            sb.AppendLine("                {");
            EmitContextReturn(sb, validator.IsBridge, failureType, "                    ");
            sb.AppendLine("                }");
            sb.AppendLine("                if (!__passed)");
            sb.AppendLine("                {");
            EmitPredicateFailure(sb, propNameLiteral, displayNameLiteral, defaultMessageLiteral, failureType, "                    ");
            sb.AppendLine("                }");
        }
        else
        {
            var passedExpr = pred.InvocationKind switch
            {
                PredicateInvocationKind.InlineExpression => $"({pred.BodyOrMethodExpression})",
                PredicateInvocationKind.GeneratedStaticHelper => pred.Arity == 1
                    ? $"__pred_{validator.SafeIdentifier}_{ruleIndex}(__prop)"
                    : $"__pred_{validator.SafeIdentifier}_{ruleIndex}(instance, __prop)",
                PredicateInvocationKind.StaticMethodGroup => pred.Arity == 1
                    ? $"{pred.BodyOrMethodExpression}(__prop)"
                    : $"{pred.BodyOrMethodExpression}(instance, __prop)",
                _ => "true",
            };

            sb.AppendLine($"                if (!{passedExpr})");
            sb.AppendLine("                {");
            EmitPredicateFailure(sb, propNameLiteral, displayNameLiteral, defaultMessageLiteral, failureType, "                    ");
            sb.AppendLine("                }");
        }

        sb.AppendLine("            }");
    }

    private static void EmitCustomRule(
        StringBuilder sb,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        PredicateRuleModel pred,
        int ruleIndex,
        string failureType)
    {
        var propNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var displayNameLiteral = SymbolDisplay.FormatLiteral(propRule.DisplayName, quote: true);
        var callee = pred.InvocationKind == PredicateInvocationKind.StaticMethodGroup
            ? pred.BodyOrMethodExpression
            : $"__custom_{validator.SafeIdentifier}_{ruleIndex}";

        sb.AppendLine("            {");
        sb.AppendLine($"                var __prop = {propRule.ValueAccessExpression};");
        sb.AppendLine($"                var __ctx = global::AotValidation.Internal.CustomValidationHelpers.RentContext(instance, {propNameLiteral}, {displayNameLiteral});");
        sb.AppendLine("                try");
        sb.AppendLine("                {");
        sb.AppendLine($"                    {callee}(__prop, __ctx);");
        sb.AppendLine("                }");
        sb.AppendLine("                finally");
        sb.AppendLine("                {");
        EmitContextReturn(sb, validator.IsBridge, failureType, "                    ");
        sb.AppendLine("                }");
        sb.AppendLine("            }");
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
        sb.AppendLine($"{indent}        errors.Add(new {failureType}(__f.PropertyName, __f.ErrorMessage, __f.AttemptedValue) {{ ErrorCode = __f.ErrorCode, CustomState = __f.CustomState, Severity = __f.Severity, FormattedMessagePlaceholderValues = __f.FormattedMessagePlaceholderValues }});");
        sb.AppendLine($"{indent}    }}");
        sb.AppendLine($"{indent}}}");
    }

    private static void EmitPredicateFailure(
        StringBuilder sb,
        string propNameLiteral,
        string displayNameLiteral,
        string defaultMessageLiteral,
        string failureType,
        string indent)
    {
        sb.AppendLine($"{indent}errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"{indent}errors.Add(new {failureType}({propNameLiteral}, {defaultMessageLiteral}, __prop)");
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{indent}    ErrorCode = \"PredicateValidator\",");
        sb.AppendLine($"{indent}    FormattedMessagePlaceholderValues = new global::System.Collections.Generic.Dictionary<string, object?>(3)");
        sb.AppendLine($"{indent}    {{");
        sb.AppendLine($"{indent}        [\"PropertyName\"] = {displayNameLiteral},");
        sb.AppendLine($"{indent}        [\"PropertyValue\"] = __prop,");
        sb.AppendLine($"{indent}        [\"PropertyPath\"] = {propNameLiteral},");
        sb.AppendLine($"{indent}    }},");
        sb.AppendLine($"{indent}}});");
    }
}
