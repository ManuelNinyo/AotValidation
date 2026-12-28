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
        PredicateRuleEmitter.EmitStaticHelperMethods(sb, validator);
        return hoistedNames;
    }

    public static void EmitPropertyRule(
        StringBuilder sb,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        int propertyIndex,
        ref int ruleIndex,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        var needsLocal = NullRangeRuleEmitter.NeedsLocalVariableForNullRange(propRule);
        var localName = $"__val_{propertyIndex}";
        if (needsLocal)
        {
            sb.AppendLine($"            var {localName} = {propRule.ValueAccessExpression};");
        }

        for (var i = 0; i < propRule.Rules.Length; i++)
        {
            var rule = propRule.Rules[i];
            if (ComparisonRuleEmitter.IsComparisonRuleKind(rule.Kind))
            {
                ComparisonRuleEmitter.EmitRuleCheck(sb, validator, propRule, rule, ruleIndex, failureType);
            }
            else if (PredicateRuleEmitter.IsPredicateRuleKind(rule.Kind))
            {
                PredicateRuleEmitter.EmitRuleCheck(sb, validator, propRule, rule, ruleIndex, failureType);
            }
            else if (needsLocal)
            {
                NullRangeRuleEmitter.EmitRuleCheck(sb, propRule, rule, localName, failureType, hoistedNames);
            }

            ruleIndex++;
        }
    }
}
