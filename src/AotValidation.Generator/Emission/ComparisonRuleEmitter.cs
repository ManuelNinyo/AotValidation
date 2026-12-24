using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Emission;

/// <summary>
/// Emits AOT-safe, zero-boxing static validation checks for equality and ordered comparison rules.
/// </summary>
internal static class ComparisonRuleEmitter
{
    public static bool IsComparisonRuleKind(RuleKind kind)
    {
        return kind is RuleKind.Equal
            or RuleKind.NotEqual
            or RuleKind.GreaterThan
            or RuleKind.GreaterThanOrEqualTo
            or RuleKind.LessThan
            or RuleKind.LessThanOrEqualTo;
    }

    public static void EmitStaticComparerFields(StringBuilder sb, ValidatorModel validator)
    {
        var fieldIndex = 0;
        foreach (var propRule in validator.PropertyRules)
        {
            foreach (var rule in propRule.Rules)
            {
                if (rule.Comparison is { ComparerRequiresStaticField: true, ComparerExpression: not null, ComparerTypeFqn: not null } cmp)
                {
                    sb.AppendLine($"        private static readonly {cmp.ComparerTypeFqn} s_comparer_{validator.SafeIdentifier}_{fieldIndex} = {cmp.ComparerExpression};");
                }

                fieldIndex++;
            }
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
        if (rule.Comparison is not { } cmp)
        {
            return;
        }

        var isPropertyOperand = cmp.OperandKind == ComparisonOperandKind.Property;
        var compareExpr = isPropertyOperand ? "__cmp" : cmp.OperandExpression;
        var comparerRef = cmp.ComparerRequiresStaticField
            ? $"s_comparer_{validator.SafeIdentifier}_{ruleIndex}"
            : cmp.ComparerExpression;

        var condition = BuildFailureCondition(rule.Kind, cmp, "__prop", compareExpr, comparerRef);
        var messageExpr = BuildErrorMessageExpression(rule.Kind, propRule.PropertyName, cmp, compareExpr);
        var errorCode = GetErrorCode(rule.Kind);
        var propertyNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);

        sb.AppendLine("            {");
        sb.AppendLine($"                var __prop = instance.{propRule.PropertyName};");
        if (isPropertyOperand)
        {
            sb.AppendLine($"                var __cmp = instance.{cmp.OperandExpression};");
        }

        sb.AppendLine($"                if ({condition})");
        sb.AppendLine("                {");
        sb.AppendLine($"                    errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                    errors.Add(new {failureType}({propertyNameLiteral}, {messageExpr}, __prop) {{ ErrorCode = \"{errorCode}\" }});");
        sb.AppendLine("                }");
        sb.AppendLine("            }");
    }

    private static string BuildFailureCondition(
        RuleKind kind,
        ComparisonRuleModel cmp,
        string propExpr,
        string compareExpr,
        string? comparerRef)
    {
        return kind is RuleKind.Equal or RuleKind.NotEqual
            ? BuildEqualityFailureCondition(kind, cmp, propExpr, compareExpr, comparerRef)
            : BuildOrderedFailureCondition(kind, cmp, propExpr, compareExpr);
    }

    private static string BuildEqualityFailureCondition(
        RuleKind kind,
        ComparisonRuleModel cmp,
        string propExpr,
        string compareExpr,
        string? comparerRef)
    {
        if (cmp.Strategy == ComparisonStrategy.DirectOperator)
        {
            return kind == RuleKind.Equal
                ? $"{propExpr} != {compareExpr}"
                : $"{propExpr} == {compareExpr}";
        }

        var isEqualCheck = cmp.Strategy switch
        {
            ComparisonStrategy.StringOrdinal =>
                $"string.Equals({propExpr}, {compareExpr}, global::System.StringComparison.Ordinal)",
            ComparisonStrategy.GenericHelper when comparerRef is not null =>
                $"global::AotValidation.Internal.ComparisonValidationHelpers.AreEqual({propExpr}, {compareExpr}, {comparerRef})",
            _ =>
                $"global::AotValidation.Internal.ComparisonValidationHelpers.AreEqual({propExpr}, {compareExpr})",
        };

        return kind == RuleKind.Equal ? $"!{isEqualCheck}" : isEqualCheck;
    }

    private static string BuildOrderedFailureCondition(
        RuleKind kind,
        ComparisonRuleModel cmp,
        string propExpr,
        string compareExpr)
    {
        if (cmp.Strategy == ComparisonStrategy.DirectOperator)
        {
            var op = kind switch
            {
                RuleKind.GreaterThan => "<=",
                RuleKind.GreaterThanOrEqualTo => "<",
                RuleKind.LessThan => ">=",
                RuleKind.LessThanOrEqualTo => ">",
                _ => throw new InvalidOperationException($"Unexpected rule kind: {kind}"),
            };

            return (cmp.PropertyIsNullableValueType, cmp.OperandIsNullableValueType) switch
            {
                (false, false) => $"{propExpr} {op} {compareExpr}",
                (false, true) => $"!{compareExpr}.HasValue || {propExpr} {op} {compareExpr}.GetValueOrDefault()",
                (true, false) => $"{propExpr}.HasValue && {propExpr}.GetValueOrDefault() {op} {compareExpr}",
                (true, true) => $"{propExpr}.HasValue && (!{compareExpr}.HasValue || {propExpr}.GetValueOrDefault() {op} {compareExpr}.GetValueOrDefault())",
            };
        }

        var bothNullableValueTypes = cmp.PropertyIsNullableValueType && cmp.OperandIsNullableValueType;
        var helperName = (kind, bothNullableValueTypes) switch
        {
            (RuleKind.GreaterThan, false) => "FailsGreaterThan",
            (RuleKind.GreaterThan, true) => "FailsGreaterThanNullable",
            (RuleKind.GreaterThanOrEqualTo, false) => "FailsGreaterThanOrEqualTo",
            (RuleKind.GreaterThanOrEqualTo, true) => "FailsGreaterThanOrEqualToNullable",
            (RuleKind.LessThan, false) => "FailsLessThan",
            (RuleKind.LessThan, true) => "FailsLessThanNullable",
            (RuleKind.LessThanOrEqualTo, false) => "FailsLessThanOrEqualTo",
            (RuleKind.LessThanOrEqualTo, true) => "FailsLessThanOrEqualToNullable",
            _ => throw new InvalidOperationException($"Unexpected rule kind: {kind}"),
        };

        return $"global::AotValidation.Internal.ComparisonValidationHelpers.{helperName}<{cmp.NonNullablePropertyTypeFqn}>({propExpr}, {compareExpr})";
    }

    private static string BuildErrorMessageExpression(
        RuleKind kind,
        string propertyName,
        ComparisonRuleModel cmp,
        string compareExpr)
    {
        var displayName = SplitPascalCase(propertyName);
        var verb = kind switch
        {
            RuleKind.Equal => "must be equal to",
            RuleKind.NotEqual => "must not be equal to",
            RuleKind.GreaterThan => "must be greater than",
            RuleKind.GreaterThanOrEqualTo => "must be greater than or equal to",
            RuleKind.LessThan => "must be less than",
            RuleKind.LessThanOrEqualTo => "must be less than or equal to",
            _ => throw new InvalidOperationException($"Unexpected rule kind: {kind}"),
        };

        if (cmp.StaticMessageLiteral is not null)
        {
            var fullMessage = $"'{displayName}' {verb} '{cmp.StaticMessageLiteral}'.";
            return SymbolDisplay.FormatLiteral(fullMessage, quote: true);
        }

        // Use interpolated string on the failure path so runtime values and CultureInfo.CurrentCulture formatting match FluentValidation.
        // Parenthesize compareExpr so colons (e.g., global::) are not parsed as interpolation format specifiers.
        var escapedDisplayName = EscapeInterpolatedText(displayName);
        return $"$\"'{escapedDisplayName}' {verb} '{{({compareExpr})}}'.\"";
    }

    private static string GetErrorCode(RuleKind kind)
    {
        return kind switch
        {
            RuleKind.Equal => "EqualValidator",
            RuleKind.NotEqual => "NotEqualValidator",
            RuleKind.GreaterThan => "GreaterThanValidator",
            RuleKind.GreaterThanOrEqualTo => "GreaterThanOrEqualValidator",
            RuleKind.LessThan => "LessThanValidator",
            RuleKind.LessThanOrEqualTo => "LessThanOrEqualValidator",
            _ => throw new InvalidOperationException($"Unexpected rule kind: {kind}"),
        };
    }

    internal static string SplitPascalCase(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 4);
        for (var i = 0; i < input.Length; i++)
        {
            var current = input[i];
            if (i > 0 && char.IsUpper(current) && !char.IsWhiteSpace(input[i - 1]))
            {
                var prevIsUpper = char.IsUpper(input[i - 1]);
                var nextIsLower = i + 1 < input.Length && char.IsLower(input[i + 1]);
                if (!prevIsUpper || nextIsLower)
                {
                    sb.Append(' ');
                }
            }

            sb.Append(current);
        }

        return sb.ToString();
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
