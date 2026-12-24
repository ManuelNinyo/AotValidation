using System.Text;
using AotValidation.Generator.Models;
using AotValidation.Generator.Rules;

namespace AotValidation.Generator.Emission;

internal static class RuleEmitter
{
    public static Dictionary<string, string> EmitHoistedFields(StringBuilder sb, ValidatorModel validator)
    {
        return NullRangeRuleEmitter.EmitHoistedFields(sb, validator);
    }

    public static void EmitPropertyRule(
        StringBuilder sb,
        PropertyRuleModel propRule,
        int propertyIndex,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        NullRangeRuleEmitter.EmitPropertyRule(sb, propRule, propertyIndex, failureType, hoistedNames);
    }
}
