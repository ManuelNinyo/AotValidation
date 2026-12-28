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
        EmitStaticHelpersForRules(sb, validator.SafeIdentifier, validator.PropertyRules, ref ruleIndex);
    }

    public static void EmitRuleCheck(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        int ruleIndex,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        if (rule.NumericEnum is not { } ne)
        {
            return;
        }

        switch (rule.Kind)
        {
            case RuleKind.PrecisionScale:
                EmitPrecisionScale(sb, indent, validator, propRule, rule, ne, ruleIndex, localName, failureType, cascadeStopStmt);
                break;
            case RuleKind.IsInEnum:
                EmitIsInEnum(sb, indent, validator, propRule, rule, ne, ruleIndex, localName, failureType, cascadeStopStmt);
                break;
            case RuleKind.IsEnumName:
                EmitIsEnumName(sb, indent, validator, propRule, rule, ne, localName, failureType, cascadeStopStmt);
                break;
        }
    }

    private static void EmitStaticHelpersForRules(
        StringBuilder sb,
        string safeValidatorId,
        EquatableArray<PropertyRuleModel> propertyRules,
        ref int ruleIndex)
    {
        for (var p = 0; p < propertyRules.Length; p++)
        {
            var propRule = propertyRules[p];
            for (var r = 0; r < propRule.Rules.Length; r++)
            {
                var rule = propRule.Rules[r];
                if (rule.Kind == RuleKind.IsInEnum &&
                    rule.NumericEnum is { IsFlagsEnum: true, EnumTypeFullyQualifiedName: not null, EnumUnderlyingTypeKeyword: not null } ne)
                {
                    EmitFlagsEnumHelper(sb, safeValidatorId, ruleIndex, ne);
                }

                ruleIndex++;
            }

            if (propRule.DependentRules.Length > 0)
            {
                EmitStaticHelpersForRules(sb, safeValidatorId, propRule.DependentRules, ref ruleIndex);
            }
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
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        NumericEnumRuleModel ne,
        int ruleIndex,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        var precisionStr = ne.Precision.ToString(CultureInfo.InvariantCulture);
        var scaleStr = ne.Scale.ToString(CultureInfo.InvariantCulture);
        var ignoreStr = ne.IgnoreTrailingZeros ? "true" : "false";
        var digitsVar = $"__digits_{ruleIndex}";
        var scaleVar = $"__actualScale_{ruleIndex}";

        string defaultMsgExpr;
        if (FailureEmitter.HasStaticDisplayName(propRule, out var displayName))
        {
            var escapedDisplay = EscapeInterpolatedText(displayName);
            defaultMsgExpr = $"$\"'{escapedDisplay}' must not be more than {precisionStr} digits in total, with allowance for {scaleStr} decimals. {{{digitsVar}}} digits and {{{scaleVar}}} decimals were found.\"";
        }
        else
        {
            var displayNameExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, localName);
            defaultMsgExpr = $"$\"'{{{displayNameExpr}}}' must not be more than {precisionStr} digits in total, with allowance for {scaleStr} decimals. {{{digitsVar}}} digits and {{{scaleVar}}} decimals were found.\"";
        }

        sb.Append(indent).AppendLine($"if (global::AotValidation.Internal.NumericEnumValidationHelpers.FailsPrecisionScale({localName}, {precisionStr}, {scaleStr}, {ignoreStr}, out var {digitsVar}, out var {scaleVar}))");
        sb.Append(indent).AppendLine("{");
        FailureEmitter.EmitFailure(
            sb,
            indent + "    ",
            validator,
            propRule,
            rule,
            localName,
            defaultMsgExpr,
            "ScalePrecisionValidator",
            failureType,
            extraFormatArgs: $"\"ExpectedPrecision\", {precisionStr}, \"ExpectedScale\", {scaleStr}, \"Digits\", {digitsVar}",
            cascadeStopStatement: cascadeStopStmt);
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitIsInEnum(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        NumericEnumRuleModel ne,
        int ruleIndex,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        var isNullable = propRule.TypeKind == PropertyTypeKind.NullableEnum;
        var valueExpr = isNullable ? $"{localName}.GetValueOrDefault()" : localName;
        var invalidCheck = BuildIsInEnumInvalidCheck(validator.SafeIdentifier, ne, ruleIndex, valueExpr);
        var condition = isNullable ? $"{localName}.HasValue && ({invalidCheck})" : invalidCheck;
        var defaultMsgExpr = FormatEnumRangeMessage(validator, propRule, localName, valueExpr);

        sb.Append(indent).AppendLine($"if ({condition})");
        sb.Append(indent).AppendLine("{");
        FailureEmitter.EmitFailure(sb, indent + "    ", validator, propRule, rule, localName, defaultMsgExpr, "EnumValidator", failureType, cascadeStopStatement: cascadeStopStmt);
        sb.Append(indent).AppendLine("}");
    }

    private static string BuildIsInEnumInvalidCheck(string safeValidatorId, NumericEnumRuleModel ne, int ruleIndex, string valueExpr)
    {
        if (ne.IsFlagsEnum)
        {
            return $"!IsValidFlagsEnum_{safeValidatorId}_{ruleIndex}({valueExpr})";
        }

        if (ne.EnumMemberNames.Length == 0)
        {
            return "true";
        }

        var pattern = new StringBuilder();
        for (var i = 0; i < ne.EnumMemberNames.Length; i++)
        {
            if (i > 0)
            {
                pattern.Append(" or ");
            }

            pattern.Append(ne.EnumTypeFullyQualifiedName).Append('.').Append(ne.EnumMemberNames[i]);
        }

        return $"{valueExpr} is not ({pattern})";
    }

    private static void EmitIsEnumName(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        NumericEnumRuleModel ne,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        var condition = BuildIsEnumNameCondition(ne, localName);
        var defaultMsgExpr = FormatEnumRangeMessage(validator, propRule, localName, localName);

        sb.Append(indent).AppendLine($"if ({condition})");
        sb.Append(indent).AppendLine("{");
        FailureEmitter.EmitFailure(sb, indent + "    ", validator, propRule, rule, localName, defaultMsgExpr, "StringEnumValidator", failureType, cascadeStopStatement: cascadeStopStmt);
        sb.Append(indent).AppendLine("}");
    }

    private static string BuildIsEnumNameCondition(NumericEnumRuleModel ne, string localName)
    {
        if (ne.EnumMemberNames.Length == 0)
        {
            return $"{localName} is not null";
        }

        if (ne.CaseSensitive)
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

            return $"{localName} is not null && {localName} is not ({pattern})";
        }

        var checks = new StringBuilder();
        for (var i = 0; i < ne.EnumMemberNames.Length; i++)
        {
            if (i > 0)
            {
                checks.Append(" && ");
            }

            var nameLiteral = SymbolDisplay.FormatLiteral(ne.EnumMemberNames[i], quote: true);
            checks.Append("!string.Equals(").Append(localName).Append(", ").Append(nameLiteral).Append(", global::System.StringComparison.OrdinalIgnoreCase)");
        }

        return $"{localName} is not null && ({checks})";
    }

    private static string FormatEnumRangeMessage(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        string localName,
        string valueExpr)
    {
        if (FailureEmitter.HasStaticDisplayName(propRule, out var displayName))
        {
            var escapedDisplay = EscapeInterpolatedText(displayName);
            return $"$\"'{escapedDisplay}' has a range of values which does not include '{{{valueExpr}}}'.\"";
        }

        var displayNameExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, localName);
        return $"$\"'{{{displayNameExpr}}}' has a range of values which does not include '{{{valueExpr}}}'.\"";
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
