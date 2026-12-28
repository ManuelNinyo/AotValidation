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
        foreach (var propRule in validator.PropertyRules)
        {
            foreach (var rule in propRule.Rules)
            {
                if (rule.Kind == RuleKind.Matches &&
                    rule.StringFormat is { RegexSource: RegexSourceKind.ConstantPattern, PatternOrExpression: not null } sf)
                {
                    var patternLiteral = SymbolDisplay.FormatLiteral(sf.PatternOrExpression, quote: true);
                    var optionsExpr = FormatRegexOptions(sf.RegexOptionsValue);
                    sb.AppendLine(
                        $"        private static readonly global::System.Text.RegularExpressions.Regex s_regex_{validator.SafeIdentifier}_{fieldIndex} = new global::System.Text.RegularExpressions.Regex({patternLiteral}, {optionsExpr}, global::System.TimeSpan.FromSeconds(2));");
                    emittedAny = true;
                }

                fieldIndex++;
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
        string localName,
        string failureType)
    {
        if (rule.StringFormat is not { } sf)
        {
            return;
        }

        switch (rule.Kind)
        {
            case RuleKind.EmailAddress:
                EmitEmailAddress(sb, propRule, sf, localName, failureType);
                break;
            case RuleKind.CreditCard:
                EmitCreditCard(sb, propRule, localName, failureType);
                break;
            case RuleKind.Matches:
                EmitMatches(sb, validator, propRule, sf, ruleIndex, localName, failureType);
                break;
        }
    }

    private static void EmitEmailAddress(
        StringBuilder sb,
        PropertyRuleModel propRule,
        StringFormatRuleModel sf,
        string localName,
        string failureType)
    {
        var helperMethod = sf.EmailMode == EmailModeKind.Net4xRegex
            ? "FailsNet4xEmail"
            : "FailsAspNetCoreEmail";
        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var messageLiteral = SymbolDisplay.FormatLiteral($"'{propRule.DisplayName}' is not a valid email address.", quote: true);

        sb.AppendLine($"            if (global::AotValidation.Internal.StringFormatValidationHelpers.{helperMethod}({localName}))");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propertyNameLiteral}, {messageLiteral}, {localName}) {{ ErrorCode = \"EmailValidator\" }});");
        sb.AppendLine("            }");
    }

    private static void EmitCreditCard(
        StringBuilder sb,
        PropertyRuleModel propRule,
        string localName,
        string failureType)
    {
        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var messageLiteral = SymbolDisplay.FormatLiteral($"'{propRule.DisplayName}' is not a valid credit card number.", quote: true);

        sb.AppendLine($"            if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsCreditCard({localName}))");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propertyNameLiteral}, {messageLiteral}, {localName}) {{ ErrorCode = \"CreditCardValidator\" }});");
        sb.AppendLine("            }");
    }

    private static void EmitMatches(
        StringBuilder sb,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        StringFormatRuleModel sf,
        int ruleIndex,
        string localName,
        string failureType)
    {
        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var messageLiteral = SymbolDisplay.FormatLiteral($"'{propRule.DisplayName}' is not in the correct format.", quote: true);

        switch (sf.RegexSource)
        {
            case RegexSourceKind.ConstantPattern:
                {
                    var fieldName = $"s_regex_{validator.SafeIdentifier}_{ruleIndex}";
                    var patternLiteral = SymbolDisplay.FormatLiteral(sf.PatternOrExpression ?? string.Empty, quote: true);
                    sb.AppendLine($"            if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsRegex({localName}, {fieldName}))");
                    sb.AppendLine("            {");
                    sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
                    sb.AppendLine($"                errors.Add(new {failureType}({propertyNameLiteral}, {messageLiteral}, {localName}) {{ ErrorCode = \"RegularExpressionValidator\", FormattedMessagePlaceholderValues = new global::System.Collections.Generic.Dictionary<string, object?>(1) {{ [\"RegularExpression\"] = {patternLiteral} }} }});");
                    sb.AppendLine("            }");
                    break;
                }

            case RegexSourceKind.StaticRegexExpression:
                {
                    var regexExpr = sf.PatternOrExpression!;
                    sb.AppendLine("            {");
                    sb.AppendLine($"                var __rx = {regexExpr};");
                    sb.AppendLine($"                if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsRegex({localName}, __rx))");
                    sb.AppendLine("                {");
                    sb.AppendLine($"                    errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
                    sb.AppendLine($"                    errors.Add(new {failureType}({propertyNameLiteral}, {messageLiteral}, {localName}) {{ ErrorCode = \"RegularExpressionValidator\", FormattedMessagePlaceholderValues = new global::System.Collections.Generic.Dictionary<string, object?>(1) {{ [\"RegularExpression\"] = __rx.ToString() }} }});");
                    sb.AppendLine("                }");
                    sb.AppendLine("            }");
                    break;
                }

            case RegexSourceKind.PropertyPattern:
                {
                    var optionsExpr = FormatRegexOptions(sf.RegexOptionsValue);
                    sb.AppendLine("            {");
                    sb.AppendLine($"                var __pattern = instance.{sf.PatternOrExpression};");
                    sb.AppendLine($"                if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsDynamicRegex({localName}, __pattern, {optionsExpr}))");
                    sb.AppendLine("                {");
                    sb.AppendLine($"                    errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
                    sb.AppendLine($"                    errors.Add(new {failureType}({propertyNameLiteral}, {messageLiteral}, {localName}) {{ ErrorCode = \"RegularExpressionValidator\", FormattedMessagePlaceholderValues = new global::System.Collections.Generic.Dictionary<string, object?>(1) {{ [\"RegularExpression\"] = __pattern }} }});");
                    sb.AppendLine("                }");
                    sb.AppendLine("            }");
                    break;
                }

            case RegexSourceKind.PropertyRegex:
                {
                    sb.AppendLine("            {");
                    sb.AppendLine($"                var __rx = instance.{sf.PatternOrExpression};");
                    sb.AppendLine($"                if (global::AotValidation.Internal.StringFormatValidationHelpers.FailsRegex({localName}, __rx))");
                    sb.AppendLine("                {");
                    sb.AppendLine($"                    errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
                    sb.AppendLine($"                    errors.Add(new {failureType}({propertyNameLiteral}, {messageLiteral}, {localName}) {{ ErrorCode = \"RegularExpressionValidator\", FormattedMessagePlaceholderValues = new global::System.Collections.Generic.Dictionary<string, object?>(1) {{ [\"RegularExpression\"] = __rx?.ToString() }} }});");
                    sb.AppendLine("                }");
                    sb.AppendLine("            }");
                    break;
                }
        }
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
