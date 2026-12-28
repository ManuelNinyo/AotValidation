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
        EmitStaticComparerFieldsForRules(sb, validator.SafeIdentifier, validator.PropertyRules, ref fieldIndex);
    }

    private static void EmitStaticComparerFieldsForRules(
        StringBuilder sb,
        string safeValidatorId,
        EquatableArray<PropertyRuleModel> propertyRules,
        ref int fieldIndex)
    {
        foreach (var propRule in propertyRules)
        {
            foreach (var rule in propRule.Rules)
            {
                if (rule.Comparison is { ComparerRequiresStaticField: true, ComparerExpression: not null, ComparerTypeFqn: not null } cmp)
                {
                    sb.AppendLine($"        private static readonly {cmp.ComparerTypeFqn} s_comparer_{safeValidatorId}_{fieldIndex} = {cmp.ComparerExpression};");
                }

                fieldIndex++;
            }

            if (propRule.DependentRules.Length > 0)
            {
                EmitStaticComparerFieldsForRules(sb, safeValidatorId, propRule.DependentRules, ref fieldIndex);
            }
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
        string? cascadeStopStatement)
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
        var messageExpr = BuildErrorMessageExpression(rule.Kind, validator, propRule, cmp, compareExpr);
        var errorCode = GetErrorCode(rule.Kind);
        var extraArgs = $"\"ComparisonValue\", ({compareExpr})";

        sb.Append(indent).AppendLine("{");
        var inner = indent + "    ";
        sb.Append(inner).AppendLine($"var __prop = {propRule.ValueAccessExpression};");
        if (isPropertyOperand)
        {
            sb.Append(inner).AppendLine($"var __cmp = instance.{cmp.OperandExpression};");
        }

        sb.Append(inner).AppendLine($"if ({condition})");
        sb.Append(inner).AppendLine("{");
        FailureEmitter.EmitFailure(
            sb,
            inner + "    ",
            validator,
            propRule,
            rule,
            "__prop",
            messageExpr,
            errorCode,
            failureType,
            extraArgs,
            cascadeStopStatement);
        sb.Append(inner).AppendLine("}");
        sb.Append(indent).AppendLine("}");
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
        ValidatorModel validator,
        PropertyRuleModel propRule,
        ComparisonRuleModel cmp,
        string compareExpr)
    {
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

        if (FailureEmitter.HasStaticDisplayName(propRule, out var staticDisplay))
        {
            if (cmp.StaticMessageLiteral is not null)
            {
                var fullMessage = $"'{staticDisplay}' {verb} '{cmp.StaticMessageLiteral}'.";
                return SymbolDisplay.FormatLiteral(fullMessage, quote: true);
            }

            var escapedDisplayName = EscapeInterpolatedText(staticDisplay);
            return $"$\"'{escapedDisplayName}' {verb} '{{({compareExpr})}}'.\"";
        }

        var displayExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, "__prop");
        if (cmp.StaticMessageLiteral is not null)
        {
            var escapedCompare = EscapeInterpolatedText(cmp.StaticMessageLiteral);
            return $"$\"'{{({displayExpr})}}' {verb} '{escapedCompare}'.\"";
        }

        return $"$\"'{{({displayExpr})}}' {verb} '{{({compareExpr})}}'.\"";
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

    private static string EscapeInterpolatedText(string text)
    {
        return text
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("{", "{{")
            .Replace("}", "}}");
    }
}
