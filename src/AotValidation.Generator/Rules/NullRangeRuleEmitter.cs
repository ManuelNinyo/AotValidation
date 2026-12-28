using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Rules;

/// <summary>
/// Emits zero-reflection, zero-boxing C# validation checks for nullability, emptiness, length, and range rules.
/// </summary>
internal static class NullRangeRuleEmitter
{
    public static Dictionary<string, string> EmitHoistedFields(StringBuilder sb, ValidatorModel validator)
    {
        var hoistedNames = new Dictionary<string, string>(StringComparer.Ordinal);
        var counter = 0;

        for (var p = 0; p < validator.PropertyRules.Length; p++)
        {
            var propRule = validator.PropertyRules[p];
            for (var r = 0; r < propRule.Rules.Length; r++)
            {
                var rule = propRule.Rules[r];
                HoistIfNeeded(sb, validator.SafeIdentifier, rule.FirstOperand, hoistedNames, ref counter);
                HoistIfNeeded(sb, validator.SafeIdentifier, rule.SecondOperand, hoistedNames, ref counter);
                HoistIfNeeded(sb, validator.SafeIdentifier, rule.ComparerOperand, hoistedNames, ref counter);
            }
        }

        if (counter > 0)
        {
            sb.AppendLine();
        }

        return hoistedNames;
    }

    public static void EmitPropertyRule(
        StringBuilder sb,
        PropertyRuleModel propRule,
        int propertyIndex,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        if (!NeedsLocalVariableForNullRange(propRule))
        {
            return;
        }

        var localName = $"__val_{propertyIndex}";
        sb.AppendLine($"            var {localName} = {propRule.ValueAccessExpression};");

        for (var i = 0; i < propRule.Rules.Length; i++)
        {
            EmitRuleCheck(sb, propRule, propRule.Rules[i], localName, failureType, hoistedNames);
        }
    }

    internal static bool NeedsLocalVariableForNullRange(PropertyRuleModel propRule)
    {
        for (var i = 0; i < propRule.Rules.Length; i++)
        {
            var rule = propRule.Rules[i];
            if (rule.Comparison is not null || rule.Predicate is not null)
            {
                continue;
            }

            if (rule.Kind == RuleKind.NotNull && IsNonNullableValueType(propRule.TypeKind))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static void HoistIfNeeded(
        StringBuilder sb,
        string safeValidatorId,
        RuleOperand? operand,
        Dictionary<string, string> hoistedNames,
        ref int counter)
    {
        if (operand is null || operand.Kind != OperandKind.HoistedStatic)
        {
            return;
        }

        var key = $"{operand.TypeFullyQualifiedName}|{operand.Expression}";
        if (hoistedNames.ContainsKey(key))
        {
            return;
        }

        var fieldName = $"__const_{safeValidatorId}_{counter++}";
        hoistedNames[key] = fieldName;
        sb.AppendLine($"        private static readonly {operand.TypeFullyQualifiedName} {fieldName} = {operand.Expression};");
    }

    private static string ResolveOperandExpression(RuleOperand operand, Dictionary<string, string> hoistedNames)
    {
        return operand.Kind switch
        {
            OperandKind.Property => $"instance.{operand.Expression}",
            OperandKind.HoistedStatic => hoistedNames[$"{operand.TypeFullyQualifiedName}|{operand.Expression}"],
            _ => operand.Expression,
        };
    }

    internal static void EmitRuleCheck(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        switch (rule.Kind)
        {
            case RuleKind.NotNull:
                EmitNotNull(sb, propRule, localName, failureType);
                break;
            case RuleKind.Null:
                EmitNull(sb, propRule, localName, failureType);
                break;
            case RuleKind.NotEmpty:
                EmitNotEmpty(sb, propRule, localName, failureType);
                break;
            case RuleKind.Empty:
                EmitEmpty(sb, propRule, localName, failureType);
                break;
            case RuleKind.Length:
                EmitLength(sb, propRule, rule, localName, failureType, hoistedNames);
                break;
            case RuleKind.MinimumLength:
                EmitMinimumLength(sb, propRule, rule, localName, failureType, hoistedNames);
                break;
            case RuleKind.MaximumLength:
                EmitMaximumLength(sb, propRule, rule, localName, failureType, hoistedNames);
                break;
            case RuleKind.ExactLength:
                EmitExactLength(sb, propRule, rule, localName, failureType, hoistedNames);
                break;
            case RuleKind.InclusiveBetween:
                EmitBetween(sb, propRule, rule, localName, failureType, hoistedNames, isInclusive: true);
                break;
            case RuleKind.ExclusiveBetween:
                EmitBetween(sb, propRule, rule, localName, failureType, hoistedNames, isInclusive: false);
                break;
        }
    }

    private static void EmitNotNull(StringBuilder sb, PropertyRuleModel propRule, string localName, string failureType)
    {
        if (IsNonNullableValueType(propRule.TypeKind))
        {
            // Non-nullable value types can never be null; NotNull always passes.
            return;
        }

        var condition = IsNullableValueType(propRule.TypeKind)
            ? $"!{localName}.HasValue"
            : $"{localName} is null";

        var messageExpr = FormatStringLiteral($"'{propRule.DisplayName}' must not be empty.");
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "NotNullValidator", failureType);
    }

    private static void EmitNull(StringBuilder sb, PropertyRuleModel propRule, string localName, string failureType)
    {
        var messageExpr = FormatStringLiteral($"'{propRule.DisplayName}' must be empty.");

        if (IsNonNullableValueType(propRule.TypeKind))
        {
            // Non-nullable value types are never null; Null always fails (matching FluentValidation).
            EmitUnconditionalFailure(sb, propRule.PropertyName, messageExpr, localName, "NullValidator", failureType);
            return;
        }

        var condition = IsNullableValueType(propRule.TypeKind)
            ? $"{localName}.HasValue"
            : $"{localName} is not null";

        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "NullValidator", failureType);
    }

    private static void EmitNotEmpty(StringBuilder sb, PropertyRuleModel propRule, string localName, string failureType)
    {
        var condition = BuildIsEmptyExpression(propRule, localName);
        var messageExpr = FormatStringLiteral($"'{propRule.DisplayName}' must not be empty.");
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "NotEmptyValidator", failureType);
    }

    private static void EmitEmpty(StringBuilder sb, PropertyRuleModel propRule, string localName, string failureType)
    {
        var condition = BuildIsNotEmptyExpression(propRule, localName);
        var messageExpr = FormatStringLiteral($"'{propRule.DisplayName}' must be empty.");
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "EmptyValidator", failureType);
    }

    private static void EmitLength(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        var minExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var maxExpr = ResolveOperandExpression(rule.SecondOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsLength({localName}, {minExpr}, {maxExpr})";
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);
        var messageExpr = $"$\"'{escapedDisplay}' must be between {{{minExpr}}} and {{{maxExpr}}} characters. You entered {{{localName}!.Length}} characters.\"";
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "LengthValidator", failureType);
    }

    private static void EmitMinimumLength(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        var minExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsMinimumLength({localName}, {minExpr})";
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);
        var messageExpr = $"$\"The length of '{escapedDisplay}' must be at least {{{minExpr}}} characters. You entered {{{localName}!.Length}} characters.\"";
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "MinimumLengthValidator", failureType);
    }

    private static void EmitMaximumLength(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        var maxExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsMaximumLength({localName}, {maxExpr})";
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);
        var messageExpr = $"$\"The length of '{escapedDisplay}' must be {{{maxExpr}}} characters or fewer. You entered {{{localName}!.Length}} characters.\"";
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "MaximumLengthValidator", failureType);
    }

    private static void EmitExactLength(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames)
    {
        var exactExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsExactLength({localName}, {exactExpr})";
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);
        var messageExpr = $"$\"'{escapedDisplay}' must be {{{exactExpr}}} characters in length. You entered {{{localName}!.Length}} characters.\"";
        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, "ExactLengthValidator", failureType);
    }

    private static void EmitBetween(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        bool isInclusive)
    {
        var fromExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var toExpr = ResolveOperandExpression(rule.SecondOperand!, hoistedNames);
        var comparerExpr = rule.ComparerOperand is not null
            ? ResolveOperandExpression(rule.ComparerOperand, hoistedNames)
            : null;

        var condition = BuildBetweenCondition(propRule, localName, fromExpr, toExpr, comparerExpr, isInclusive);
        var escapedDisplay = EscapeInterpolatedText(propRule.DisplayName);
        var suffix = isInclusive ? string.Empty : " (exclusive)";
        var messageExpr = $"$\"'{escapedDisplay}' must be between {{({fromExpr})}} and {{({toExpr})}}{suffix}. You entered {{{localName}}}.\"";
        var errorCode = isInclusive ? "InclusiveBetweenValidator" : "ExclusiveBetweenValidator";

        EmitConditionalFailure(sb, condition, propRule.PropertyName, messageExpr, localName, errorCode, failureType);
    }

    private static string BuildBetweenCondition(
        PropertyRuleModel propRule,
        string localName,
        string fromExpr,
        string toExpr,
        string? comparerExpr,
        bool isInclusive)
    {
        if (comparerExpr is null && propRule.SupportsDirectComparison)
        {
            var loOp = isInclusive ? ">=" : ">";
            var hiOp = isInclusive ? "<=" : "<";

            if (IsNullableValueType(propRule.TypeKind))
            {
                return $"{localName}.HasValue && !({localName}.GetValueOrDefault() {loOp} {fromExpr} && {localName}.GetValueOrDefault() {hiOp} {toExpr})";
            }

            return $"!({localName} {loOp} {fromExpr} && {localName} {hiOp} {toExpr})";
        }

        var helperPrefix = isInclusive ? "FailsInclusiveBetween" : "FailsExclusiveBetween";

        if (comparerExpr is not null)
        {
            if (IsNonNullableValueType(propRule.TypeKind) || IsNullableValueType(propRule.TypeKind))
            {
                return $"global::AotValidation.Internal.RangeValidationHelpers.{helperPrefix}WithComparer({localName}, {fromExpr}, {toExpr}, {comparerExpr})";
            }

            return $"global::AotValidation.Internal.RangeValidationHelpers.{helperPrefix}RefWithComparer({localName}, {fromExpr}, {toExpr}, {comparerExpr})";
        }

        if (IsNonNullableValueType(propRule.TypeKind) || IsNullableValueType(propRule.TypeKind))
        {
            return $"global::AotValidation.Internal.RangeValidationHelpers.{helperPrefix}({localName}, {fromExpr}, {toExpr})";
        }

        return $"global::AotValidation.Internal.RangeValidationHelpers.{helperPrefix}Ref({localName}, {fromExpr}, {toExpr})";
    }

    private static string BuildIsEmptyExpression(PropertyRuleModel propRule, string localName)
    {
        return propRule.TypeKind switch
        {
            PropertyTypeKind.String => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsNullOrWhiteSpace({localName})",
            PropertyTypeKind.Array => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyArray({localName})",
            PropertyTypeKind.List => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyList({localName})",
            PropertyTypeKind.GenericCollection => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyCollection<{propRule.ElementOrUnderlyingTypeName}>({localName})",
            PropertyTypeKind.ReadOnlyCollection => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyReadOnlyCollection<{propRule.ElementOrUnderlyingTypeName}>({localName})",
            PropertyTypeKind.NonGenericCollection => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyNonGenericCollection({localName})",
            PropertyTypeKind.GenericEnumerable => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyEnumerable<{propRule.ElementOrUnderlyingTypeName}>({localName})",
            PropertyTypeKind.NonGenericEnumerable => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyNonGenericEnumerable({localName})",
            PropertyTypeKind.PrimitiveValueType or PropertyTypeKind.EnumValueType => $"{localName} == default",
            PropertyTypeKind.OtherValueType => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsDefaultValue({localName})",
            PropertyTypeKind.NullablePrimitive or PropertyTypeKind.NullableEnum or PropertyTypeKind.NullableOtherValueType => $"!{localName}.HasValue",
            PropertyTypeKind.Object => $"global::AotValidation.Internal.NullabilityValidationHelpers.IsEmptyObject({localName})",
            _ => $"{localName} is null",
        };
    }

    private static string BuildIsNotEmptyExpression(PropertyRuleModel propRule, string localName)
    {
        return propRule.TypeKind switch
        {
            PropertyTypeKind.PrimitiveValueType or PropertyTypeKind.EnumValueType => $"{localName} != default",
            PropertyTypeKind.NullablePrimitive or PropertyTypeKind.NullableEnum or PropertyTypeKind.NullableOtherValueType => $"{localName}.HasValue",
            PropertyTypeKind.Reference => $"{localName} is not null",
            _ => $"!{BuildIsEmptyExpression(propRule, localName)}",
        };
    }

    private static void EmitConditionalFailure(
        StringBuilder sb,
        string condition,
        string propertyName,
        string messageExpression,
        string attemptedValueExpression,
        string errorCode,
        string failureType)
    {
        var propNameLiteral = FormatStringLiteral(propertyName);
        var errorCodeLiteral = FormatStringLiteral(errorCode);

        sb.AppendLine($"            if ({condition})");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propNameLiteral}, {messageExpression}, {attemptedValueExpression}) {{ ErrorCode = {errorCodeLiteral} }});");
        sb.AppendLine("            }");
    }

    private static void EmitUnconditionalFailure(
        StringBuilder sb,
        string propertyName,
        string messageExpression,
        string attemptedValueExpression,
        string errorCode,
        string failureType)
    {
        var propNameLiteral = FormatStringLiteral(propertyName);
        var errorCodeLiteral = FormatStringLiteral(errorCode);

        sb.AppendLine($"            errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"            errors.Add(new {failureType}({propNameLiteral}, {messageExpression}, {attemptedValueExpression}) {{ ErrorCode = {errorCodeLiteral} }});");
    }

    private static bool IsNonNullableValueType(PropertyTypeKind kind)
    {
        return kind is PropertyTypeKind.PrimitiveValueType
            or PropertyTypeKind.EnumValueType
            or PropertyTypeKind.OtherValueType;
    }

    private static bool IsNullableValueType(PropertyTypeKind kind)
    {
        return kind is PropertyTypeKind.NullablePrimitive
            or PropertyTypeKind.NullableEnum
            or PropertyTypeKind.NullableOtherValueType;
    }

    private static string FormatStringLiteral(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

    private static string EscapeInterpolatedText(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("{", "{{")
            .Replace("}", "}}");
    }
}
