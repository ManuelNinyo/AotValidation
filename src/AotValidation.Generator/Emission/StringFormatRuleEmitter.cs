using System.Globalization;
using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Emission;

/// <summary>
/// Emits AOT-safe, zero-allocation static validation checks for <c>EmailAddress</c>, <c>CreditCard</c>, and <c>Matches</c>.
/// </summary>
internal static class StringFormatRuleEmitter
{
    public static bool IsStringFormatRuleKind(RuleKind kind)
    {
        return kind is RuleKind.EmailAddress
            or RuleKind.CreditCard
            or RuleKind.Matches;
    }

    public static void EmitStaticRegexFields(StringBuilder sb, ValidatorModel validator)
    {
        var fieldIndex = 0;
        var emittedAny = false;
        EmitStaticRegexFieldsForRules(sb, validator.SafeIdentifier, validator.PropertyRules, ref fieldIndex, ref emittedAny);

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
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        if (rule.StringFormat is not { } sf)
        {
            return;
        }

        switch (rule.Kind)
        {
            case RuleKind.EmailAddress:
                EmitEmailAddress(sb, indent, validator, propRule, rule, sf, localName, failureType, cascadeStopStmt);
                break;
            case RuleKind.CreditCard:
                EmitCreditCard(sb, indent, validator, propRule, rule, localName, failureType, cascadeStopStmt);
                break;
            case RuleKind.Matches:
                EmitMatches(sb, indent, validator, propRule, rule, sf, ruleIndex, localName, failureType, cascadeStopStmt);
                break;
        }
    }

    private static void EmitStaticRegexFieldsForRules(
        StringBuilder sb,
        string safeValidatorId,
        EquatableArray<PropertyRuleModel> propertyRules,
        ref int fieldIndex,
        ref bool emittedAny)
    {
        for (var p = 0; p < propertyRules.Length; p++)
        {
            var propRule = propertyRules[p];
            for (var r = 0; r < propRule.Rules.Length; r++)
            {
                var rule = propRule.Rules[r];
                if (rule.Kind == RuleKind.Matches &&
                    rule.StringFormat is { RegexSource: RegexSourceKind.ConstantPattern, PatternOrExpression: not null } sf)
                {
                    var patternLiteral = SymbolDisplay.FormatLiteral(sf.PatternOrExpression, quote: true);
                    var optionsExpr = FormatRegexOptions(sf.RegexOptionsValue);
                    sb.AppendLine(
                        $"        private static readonly global::System.Text.RegularExpressions.Regex s_regex_{safeValidatorId}_{fieldIndex} = new global::System.Text.RegularExpressions.Regex({patternLiteral}, {optionsExpr}, global::System.TimeSpan.FromSeconds(2));");
                    emittedAny = true;
                }

                fieldIndex++;
            }

            if (propRule.DependentRules.Length > 0)
            {
                EmitStaticRegexFieldsForRules(sb, safeValidatorId, propRule.DependentRules, ref fieldIndex, ref emittedAny);
            }
        }
    }

    private static void EmitEmailAddress(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        StringFormatRuleModel sf,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        var helperMethod = sf.EmailMode == EmailModeKind.Net4xRegex
            ? "FailsNet4xEmail"
            : "FailsAspNetCoreEmail";
        var defaultMsgExpr = FormatDefaultMessage(validator, propRule, localName, "is not a valid email address.");

        sb.Append(indent).AppendLine($"if (global::AotValidation.Internal.StringFormatValidationHelpers.{helperMethod}({localName}))");
        sb.Append(indent).AppendLine("{");
        FailureEmitter.EmitFailure(
            sb,
            indent + "    ",
            validator,
            propRule,
            rule,
            localName,
            defaultMsgExpr,
            "EmailValidator",
            failureType,
            cascadeStopStatement: cascadeStopStmt);
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitCreditCard(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        var defaultMsgExpr = FormatDefaultMessage(validator, propRule, localName, "is not a valid credit card number.");

        sb.Append(indent).AppendLine($"if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsCreditCard({localName}))");
        sb.Append(indent).AppendLine("{");
        FailureEmitter.EmitFailure(
            sb,
            indent + "    ",
            validator,
            propRule,
            rule,
            localName,
            defaultMsgExpr,
            "CreditCardValidator",
            failureType,
            cascadeStopStatement: cascadeStopStmt);
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitMatches(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        StringFormatRuleModel sf,
        int ruleIndex,
        string localName,
        string failureType,
        string? cascadeStopStmt)
    {
        var defaultMsgExpr = FormatDefaultMessage(validator, propRule, localName, "is not in the correct format.");

        if (sf.RegexSource == RegexSourceKind.ConstantPattern)
        {
            var fieldName = $"s_regex_{validator.SafeIdentifier}_{ruleIndex}";
            var patternLiteral = SymbolDisplay.FormatLiteral(sf.PatternOrExpression ?? string.Empty, quote: true);
            sb.Append(indent).AppendLine($"if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsRegex({localName}, {fieldName}))");
            sb.Append(indent).AppendLine("{");
            EmitMatchesFailure(sb, indent + "    ", validator, propRule, rule, localName, defaultMsgExpr, failureType, patternLiteral, cascadeStopStmt);
            sb.Append(indent).AppendLine("}");
            return;
        }

        EmitDynamicMatches(sb, indent, validator, propRule, rule, sf, localName, defaultMsgExpr, failureType, cascadeStopStmt);
    }

    private static void EmitDynamicMatches(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        StringFormatRuleModel sf,
        string localName,
        string defaultMsgExpr,
        string failureType,
        string? cascadeStopStmt)
    {
        var innerIndent = indent + "    ";
        var failIndent = indent + "        ";

        string setupStmt;
        string checkExpr;
        string regexTextExpr;
        switch (sf.RegexSource)
        {
            case RegexSourceKind.StaticRegexExpression:
                setupStmt = $"var __rx = {sf.PatternOrExpression!};";
                checkExpr = $"global::AotValidation.Internal.StringFormatValidationHelpers.FailsRegex({localName}, __rx)";
                regexTextExpr = "__rx.ToString()";
                break;
            case RegexSourceKind.PropertyPattern:
                setupStmt = $"var __pattern = instance.{sf.PatternOrExpression};";
                checkExpr = $"global::AotValidation.Internal.StringFormatValidationHelpers.FailsDynamicRegex({localName}, __pattern, {FormatRegexOptions(sf.RegexOptionsValue)})";
                regexTextExpr = "__pattern";
                break;
            case RegexSourceKind.PropertyRegex:
                setupStmt = $"var __rx = instance.{sf.PatternOrExpression};";
                checkExpr = $"global::AotValidation.Internal.StringFormatValidationHelpers.FailsRegex({localName}, __rx)";
                regexTextExpr = "__rx?.ToString()";
                break;
            default:
                return;
        }

        sb.Append(indent).AppendLine("{");
        sb.Append(innerIndent).AppendLine(setupStmt);
        sb.Append(innerIndent).AppendLine($"if ({checkExpr})");
        sb.Append(innerIndent).AppendLine("{");
        EmitMatchesFailure(sb, failIndent, validator, propRule, rule, localName, defaultMsgExpr, failureType, regexTextExpr, cascadeStopStmt);
        sb.Append(innerIndent).AppendLine("}");
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitMatchesFailure(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string defaultMsgExpr,
        string failureType,
        string regexTextExpr,
        string? cascadeStopStmt)
    {
        var placeholders = $"new global::System.Collections.Generic.Dictionary<string, object?>(1) {{ [\"RegularExpression\"] = {regexTextExpr} }}";
        FailureEmitter.EmitFailure(
            sb,
            indent,
            validator,
            propRule,
            rule,
            localName,
            defaultMsgExpr,
            "RegularExpressionValidator",
            failureType,
            extraFormatArgs: $"\"RegularExpression\", {regexTextExpr}",
            cascadeStopStatement: cascadeStopStmt,
            placeholderValuesExpr: placeholders);
    }

    private static string FormatDefaultMessage(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        string valueExpr,
        string suffix)
    {
        if (FailureEmitter.HasStaticDisplayName(propRule, out var displayName))
        {
            return SymbolDisplay.FormatLiteral($"'{displayName}' {suffix}", quote: true);
        }

        var displayNameExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, valueExpr);
        return $"$\"'{{{displayNameExpr}}}' {suffix}\"";
    }

    private static string FormatRegexOptions(int optionsValue)
    {
        return optionsValue == 0
            ? "global::System.Text.RegularExpressions.RegexOptions.None"
            : string.Format(
                CultureInfo.InvariantCulture,
                "(global::System.Text.RegularExpressions.RegexOptions){0}",
                optionsValue);
    }
}
