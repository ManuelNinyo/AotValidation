using System.Globalization;
using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Emission;

/// <summary>
/// Emits AOT-safe, zero-reflection, zero-boxing static validation checks for <c>PrecisionScale</c>, <c>IsInEnum</c>, and <c>IsEnumName</c>.
/// </summary>
internal static class NumericEnumRuleEmitter
{
    public static bool IsNumericEnumRuleKind(RuleKind kind)
    {
        return kind is RuleKind.PrecisionScale
            or RuleKind.IsInEnum
            or RuleKind.IsEnumName;
    }

    public static void EmitStaticHelpers(StringBuilder sb, ValidatorModel validator)
    {
        var ruleIndex = 0;
        foreach (var propRule in validator.PropertyRules)
        {
            foreach (var rule in propRule.Rules)
            {
                if (rule.Kind == RuleKind.IsInEnum &&
                    rule.NumericEnum is { IsFlagsEnum: true, EnumTypeFullyQualifiedName: not null, EnumUnderlyingTypeKeyword: not null } ne)
                {
                    EmitFlagsEnumHelper(sb, validator.SafeIdentifier, ruleIndex, ne);
                }

                ruleIndex++;
            }
        }
    }

    public static void EmitRuleCheck(
        StringBuilder sb,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        int ruleIndex,
        string localName,
        string failureType)
    {
        if (rule.NumericEnum is not { } ne)
        {
            return;
        }

        switch (rule.Kind)
        {
            case RuleKind.PrecisionScale:
                EmitPrecisionScale(sb, propRule, ne, ruleIndex, localName, failureType);
                break;
            case RuleKind.IsInEnum:
                EmitIsInEnum(sb, validator, propRule, ne, ruleIndex, localName, failureType);
                break;
            case RuleKind.IsEnumName:
                EmitIsEnumName(sb, propRule, ne, localName, failureType);
                break;
        }
    }

    private static void EmitFlagsEnumHelper(
        StringBuilder sb,
        string safeValidatorId,
        int ruleIndex,
        NumericEnumRuleModel ne)
    {
        sb.AppendLine($"        private static bool IsValidFlagsEnum_{safeValidatorId}_{ruleIndex}({ne.EnumTypeFullyQualifiedName} value)");
        sb.AppendLine("        {");
        sb.AppendLine($"            var __raw = unchecked((ulong)({ne.EnumUnderlyingTypeKeyword})value);");
        sb.AppendLine($"            if (__raw == 0UL) return {(ne.HasZeroMember ? "true" : "false")};");
        sb.AppendLine("            var __mask = 0UL;");
        for (var i = 0; i < ne.EnumDistinctRawValues.Length; i++)
        {
            var rawLiteral = string.Format(CultureInfo.InvariantCulture, "{0}UL", ne.EnumDistinctRawValues[i]);
            sb.AppendLine($"            if ((__raw & {rawLiteral}) == {rawLiteral}) __mask |= {rawLiteral};");
        }

        sb.AppendLine("            return __mask == __raw;");
        sb.AppendLine("        }");
        sb.AppendLine();
    }

    private static void EmitPrecisionScale(
        StringBuilder sb,
        PropertyRuleModel propRule,
        NumericEnumRuleModel ne,
        int ruleIndex,
        string localName,
        string failureType)
    {
        var precisionStr = ne.Precision.ToString(CultureInfo.InvariantCulture);
        var scaleStr = ne.Scale.ToString(CultureInfo.InvariantCulture);
        var ignoreStr = ne.IgnoreTrailingZeros ? "true" : "false";
        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);
        var digitsVar = $"__digits_{ruleIndex}";
        var scaleVar = $"__actualScale_{ruleIndex}";

        sb.AppendLine($"            if (global::AotValidation.Internal.NumericEnumValidationHelpers.FailsPrecisionScale({localName}, {precisionStr}, {scaleStr}, {ignoreStr}, out var {digitsVar}, out var {scaleVar}))");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propertyNameLiteral}, $\"'{escapedDisplay}' must not be more than {precisionStr} digits in total, with allowance for {scaleStr} decimals. {{{digitsVar}}} digits and {{{scaleVar}}} decimals were found.\", {localName}) {{ ErrorCode = \"ScalePrecisionValidator\" }});");
        sb.AppendLine("            }");
    }

    private static void EmitIsInEnum(
        StringBuilder sb,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        NumericEnumRuleModel ne,
        int ruleIndex,
        string localName,
        string failureType)
    {
        var isNullable = propRule.TypeKind == PropertyTypeKind.NullableEnum;
        var valueExpr = isNullable ? $"{localName}.GetValueOrDefault()" : localName;

        string invalidCheck;
        if (ne.IsFlagsEnum)
        {
            invalidCheck = $"!IsValidFlagsEnum_{validator.SafeIdentifier}_{ruleIndex}({valueExpr})";
        }
        else if (ne.EnumMemberNames.Length == 0)
        {
            invalidCheck = "true";
        }
        else
        {
            var pattern = new StringBuilder();
            for (var i = 0; i < ne.EnumMemberNames.Length; i++)
            {
                if (i > 0)
                {
                    pattern.Append(" or ");
                }

                pattern.Append(ne.EnumTypeFullyQualifiedName);
                pattern.Append('.');
                pattern.Append(ne.EnumMemberNames[i]);
            }

            invalidCheck = $"{valueExpr} is not ({pattern})";
        }

        var condition = isNullable
            ? $"{localName}.HasValue && ({invalidCheck})"
            : invalidCheck;

        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);

        sb.AppendLine($"            if ({condition})");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propertyNameLiteral}, $\"'{escapedDisplay}' has a range of values which does not include '{{{valueExpr}}}'.\", {localName}) {{ ErrorCode = \"EnumValidator\" }});");
        sb.AppendLine("            }");
    }

    private static void EmitIsEnumName(
        StringBuilder sb,
        PropertyRuleModel propRule,
        NumericEnumRuleModel ne,
        string localName,
        string failureType)
    {
        string condition;
        if (ne.EnumMemberNames.Length == 0)
        {
            condition = $"{localName} is not null";
        }
        else if (ne.CaseSensitive)
        {
            var pattern = new StringBuilder();
            for (var i = 0; i < ne.EnumMemberNames.Length; i++)
            {
                if (i > 0)
                {
                    pattern.Append(" or ");
                }

                pattern.Append(SymbolDisplay.FormatLiteral(ne.EnumMemberNames[i], quote: true));
            }

            condition = $"{localName} is not null && {localName} is not ({pattern})";
        }
        else
        {
            var checks = new StringBuilder();
            for (var i = 0; i < ne.EnumMemberNames.Length; i++)
            {
                if (i > 0)
                {
                    checks.Append(" && ");
                }

                var nameLiteral = SymbolDisplay.FormatLiteral(ne.EnumMemberNames[i], quote: true);
                checks.Append("!string.Equals(");
                checks.Append(localName);
                checks.Append(", ");
                checks.Append(nameLiteral);
                checks.Append(", global::System.StringComparison.OrdinalIgnoreCase)");
            }

            condition = $"{localName} is not null && ({checks})";
        }

        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);

        sb.AppendLine($"            if ({condition})");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propertyNameLiteral}, $\"'{escapedDisplay}' has a range of values which does not include '{{{localName}}}'.\", {localName}) {{ ErrorCode = \"StringEnumValidator\" }});");
        sb.AppendLine("            }");
    }

    private static string EscapeInterpolatedText(string text)
    {
        return text
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("{", "{{")
            .Replace("}", "}}");
    }
}
