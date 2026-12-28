using System.Text;
using AotValidation.Generator.Models;
using AotValidation.Generator.Rules;

namespace AotValidation.Generator.Emission;

internal static class RuleEmitter
{
    public static Dictionary<string, string> EmitHoistedFields(StringBuilder sb, ValidatorModel validator)
    {
        var hoistedNames = NullRangeRuleEmitter.EmitHoistedFields(sb, validator);
        ComparisonRuleEmitter.EmitStaticComparerFields(sb, validator);
        StringFormatRuleEmitter.EmitStaticRegexFields(sb, validator);
        NumericEnumRuleEmitter.EmitStaticHelpers(sb, validator);
        PredicateRuleEmitter.EmitStaticHelperMethods(sb, validator);
        return hoistedNames;
    }

    public static void EmitPropertyRuleList(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        EquatableArray<PropertyRuleModel> propertyRules,
        ref int propertyIndex,
        ref int ruleIndex,
        string resultType,
        string failureType,
        Dictionary<string, string> hoistedNames,
        bool hasRuntimeCascadeParams)
    {
        for (var i = 0; i < propertyRules.Length; i++)
        {
            EmitPropertyRule(
                sb,
                indent,
                validator,
                propertyRules[i],
                ref propertyIndex,
                ref ruleIndex,
                resultType,
                failureType,
                hoistedNames,
                hasRuntimeCascadeParams);

            var hasNextRule = i < propertyRules.Length - 1;
            if (hasNextRule)
            {
                EmitClassLevelCascadeCheck(sb, indent, validator, resultType, hasRuntimeCascadeParams);
            }
        }
    }

    private static void EmitPropertyRule(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        ref int propertyIndex,
        ref int ruleIndex,
        string resultType,
        string failureType,
        Dictionary<string, string> hoistedNames,
        bool hasRuntimeCascadeParams)
    {
        var currentPropIndex = propertyIndex++;
        var hasDependentRules = propRule.DependentRules.Length > 0;
        var errorsBeforeVar = $"__errorsBefore_{currentPropIndex}";
        if (hasDependentRules)
        {
            sb.Append(indent).AppendLine($"var {errorsBeforeVar} = errors?.Count ?? 0;");
        }

        var needsLocal = NullRangeRuleEmitter.NeedsLocalVariableForNullRange(propRule);
        var localName = $"__val_{currentPropIndex}";
        if (needsLocal)
        {
            sb.Append(indent).AppendLine($"var {localName} = {propRule.ValueAccessExpression};");
        }

        var effectiveRuleCascade = ResolveEffectiveRuleCascade(validator, propRule);
        var needsRuleCascadeLoop = propRule.Rules.Length > 1 && effectiveRuleCascade != CascadeModeKind.Continue;

        var bodyIndent = needsRuleCascadeLoop ? indent + "    " : indent;
        if (needsRuleCascadeLoop)
        {
            sb.Append(indent).AppendLine("do");
            sb.Append(indent).AppendLine("{");
        }

        EmitRuleChecks(sb, bodyIndent, validator, propRule, localName, needsLocal, needsRuleCascadeLoop, effectiveRuleCascade, hasRuntimeCascadeParams, ref ruleIndex, failureType, hoistedNames);

        if (needsRuleCascadeLoop)
        {
            sb.Append(indent).AppendLine("} while (false);");
        }

        if (hasDependentRules)
        {
            sb.Append(indent).AppendLine($"if ((errors?.Count ?? 0) == {errorsBeforeVar})");
            sb.Append(indent).AppendLine("{");
            EmitPropertyRuleList(sb, indent + "    ", validator, propRule.DependentRules, ref propertyIndex, ref ruleIndex, resultType, failureType, hoistedNames, hasRuntimeCascadeParams);
            sb.Append(indent).AppendLine("}");
        }
    }

    private static void EmitRuleChecks(
        StringBuilder sb,
        string bodyIndent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        string localName,
        bool needsLocal,
        bool needsRuleCascadeLoop,
        CascadeModeKind effectiveRuleCascade,
        bool hasRuntimeCascadeParams,
        ref int ruleIndex,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        for (var i = 0; i < propRule.Rules.Length; i++)
        {
            var rule = propRule.Rules[i];
            var isLastInRule = i == propRule.Rules.Length - 1;
            var cascadeStopStmt = needsRuleCascadeLoop && !isLastInRule
                ? GetRuleCascadeStopStatement(effectiveRuleCascade, hasRuntimeCascadeParams)
                : null;

            if (ComparisonRuleEmitter.IsComparisonRuleKind(rule.Kind))
            {
                ComparisonRuleEmitter.EmitRuleCheck(sb, bodyIndent, validator, propRule, rule, ruleIndex, failureType, cascadeStopStmt);
            }
            else if (StringFormatRuleEmitter.IsStringFormatRuleKind(rule.Kind))
            {
                StringFormatRuleEmitter.EmitRuleCheck(sb, bodyIndent, validator, propRule, rule, ruleIndex, localName, failureType, cascadeStopStmt);
            }
            else if (NumericEnumRuleEmitter.IsNumericEnumRuleKind(rule.Kind))
            {
                NumericEnumRuleEmitter.EmitRuleCheck(sb, bodyIndent, validator, propRule, rule, ruleIndex, localName, failureType, cascadeStopStmt);
            }
            else if (PredicateRuleEmitter.IsPredicateRuleKind(rule.Kind))
            {
                PredicateRuleEmitter.EmitRuleCheck(sb, bodyIndent, validator, propRule, rule, ruleIndex, failureType, cascadeStopStmt);
            }
            else if (needsLocal)
            {
                NullRangeRuleEmitter.EmitRuleCheck(sb, bodyIndent, validator, propRule, rule, localName, failureType, hoistedNames, cascadeStopStmt);
            }

            ruleIndex++;
        }
    }

    private static string GetRuleCascadeStopStatement(CascadeModeKind effectiveRuleCascade, bool hasRuntimeCascadeParams)
    {
        if (effectiveRuleCascade == CascadeModeKind.Stop)
        {
            return "break;";
        }

        return hasRuntimeCascadeParams
            ? "if (__ruleCascade == global::AotValidation.CascadeMode.Stop) { break; }"
            : "if (global::AotValidation.ValidatorOptions.Global.DefaultRuleLevelCascadeMode == global::AotValidation.CascadeMode.Stop) { break; }";
    }

    private static CascadeModeKind ResolveEffectiveRuleCascade(ValidatorModel validator, PropertyRuleModel propRule)
    {
        if (propRule.CascadeModeOverride != CascadeModeKind.Unspecified)
        {
            return propRule.CascadeModeOverride;
        }

        return validator.RuleLevelCascadeMode;
    }

    private static void EmitClassLevelCascadeCheck(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        string resultType,
        bool hasRuntimeCascadeParams)
    {
        if (validator.ClassLevelCascadeMode == CascadeModeKind.Continue)
        {
            return;
        }

        if (validator.ClassLevelCascadeMode == CascadeModeKind.Stop)
        {
            sb.Append(indent).AppendLine("if (errors is not null)");
            sb.Append(indent).AppendLine("{");
            sb.Append(indent).AppendLine($"    return new {resultType}(errors);");
            sb.Append(indent).AppendLine("}");
            return;
        }

        var condition = hasRuntimeCascadeParams
            ? "errors is not null && __classCascade == global::AotValidation.CascadeMode.Stop"
            : "errors is not null && global::AotValidation.ValidatorOptions.Global.DefaultClassLevelCascadeMode == global::AotValidation.CascadeMode.Stop";

        sb.Append(indent).AppendLine($"if ({condition})");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).AppendLine($"    return new {resultType}(errors);");
        sb.Append(indent).AppendLine("}");
    }
}
