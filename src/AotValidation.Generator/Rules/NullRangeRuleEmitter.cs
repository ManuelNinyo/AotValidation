using System.Text;
using AotValidation.Generator.Emission;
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

        EmitHoistedFieldsForRules(sb, validator.SafeIdentifier, validator.PropertyRules, hoistedNames, ref counter);

        if (counter > 0)
        {
            sb.AppendLine();
        }

        return hoistedNames;
    }

    private static void EmitHoistedFieldsForRules(
        StringBuilder sb,
        string safeValidatorId,
        EquatableArray<PropertyRuleModel> propertyRules,
        Dictionary<string, string> hoistedNames,
        ref int counter)
    {
        for (var p = 0; p < propertyRules.Length; p++)
        {
            var propRule = propertyRules[p];
            for (var r = 0; r < propRule.Rules.Length; r++)
            {
                var rule = propRule.Rules[r];
                HoistIfNeeded(sb, safeValidatorId, rule.FirstOperand, hoistedNames, ref counter);
                HoistIfNeeded(sb, safeValidatorId, rule.SecondOperand, hoistedNames, ref counter);
                HoistIfNeeded(sb, safeValidatorId, rule.ComparerOperand, hoistedNames, ref counter);
            }

            if (propRule.DependentRules.Length > 0)
            {
                EmitHoistedFieldsForRules(sb, safeValidatorId, propRule.DependentRules, hoistedNames, ref counter);
            }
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
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        string? cascadeStopStatement)
    {
        switch (rule.Kind)
        {
            case RuleKind.NotNull:
                EmitNotNull(sb, indent, validator, propRule, rule, localName, failureType, cascadeStopStatement);
                break;
            case RuleKind.Null:
                EmitNull(sb, indent, validator, propRule, rule, localName, failureType, cascadeStopStatement);
                break;
            case RuleKind.NotEmpty:
                EmitNotEmpty(sb, indent, validator, propRule, rule, localName, failureType, cascadeStopStatement);
                break;
            case RuleKind.Empty:
                EmitEmpty(sb, indent, validator, propRule, rule, localName, failureType, cascadeStopStatement);
                break;
            case RuleKind.Length:
                EmitLength(sb, indent, validator, propRule, rule, localName, failureType, hoistedNames, cascadeStopStatement);
                break;
            case RuleKind.MinimumLength:
                EmitMinimumLength(sb, indent, validator, propRule, rule, localName, failureType, hoistedNames, cascadeStopStatement);
                break;
            case RuleKind.MaximumLength:
                EmitMaximumLength(sb, indent, validator, propRule, rule, localName, failureType, hoistedNames, cascadeStopStatement);
                break;
            case RuleKind.ExactLength:
                EmitExactLength(sb, indent, validator, propRule, rule, localName, failureType, hoistedNames, cascadeStopStatement);
                break;
            case RuleKind.InclusiveBetween:
                EmitBetween(sb, indent, validator, propRule, rule, localName, failureType, hoistedNames, isInclusive: true, cascadeStopStatement);
                break;
            case RuleKind.ExclusiveBetween:
                EmitBetween(sb, indent, validator, propRule, rule, localName, failureType, hoistedNames, isInclusive: false, cascadeStopStatement);
                break;
        }
    }

    private static void EmitNotNull(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        string? cascadeStopStatement)
    {
        if (IsNonNullableValueType(propRule.TypeKind))
        {
            return;
        }

        var condition = IsNullableValueType(propRule.TypeKind)
            ? $"!{localName}.HasValue"
            : $"{localName} is null";

        var messageExpr = BuildSimpleDefaultMessage(validator, propRule, localName, "must not be empty.");
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "NotNullValidator", failureType, null, cascadeStopStatement);
    }

    private static void EmitNull(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        string? cascadeStopStatement)
    {
        var messageExpr = BuildSimpleDefaultMessage(validator, propRule, localName, "must be empty.");

        if (IsNonNullableValueType(propRule.TypeKind))
        {
            FailureEmitter.EmitFailure(sb, indent, validator, propRule, rule, localName, messageExpr, "NullValidator", failureType, null, cascadeStopStatement);
            return;
        }

        var condition = IsNullableValueType(propRule.TypeKind)
            ? $"{localName}.HasValue"
            : $"{localName} is not null";

        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "NullValidator", failureType, null, cascadeStopStatement);
    }

    private static void EmitNotEmpty(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        string? cascadeStopStatement)
    {
        var condition = BuildIsEmptyExpression(propRule, localName);
        var messageExpr = BuildSimpleDefaultMessage(validator, propRule, localName, "must not be empty.");
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "NotEmptyValidator", failureType, null, cascadeStopStatement);
    }

    private static void EmitEmpty(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        string? cascadeStopStatement)
    {
        var condition = BuildIsNotEmptyExpression(propRule, localName);
        var messageExpr = BuildSimpleDefaultMessage(validator, propRule, localName, "must be empty.");
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "EmptyValidator", failureType, null, cascadeStopStatement);
    }

    private static void EmitLength(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        string? cascadeStopStatement)
    {
        var minExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var maxExpr = ResolveOperandExpression(rule.SecondOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsLength({localName}, {minExpr}, {maxExpr})";
        var displayPart = FormatDisplayNameForInterpolation(validator, propRule, localName);
        var messageExpr = $"$\"'{displayPart}' must be between {{{minExpr}}} and {{{maxExpr}}} characters. You entered {{{localName}!.Length}} characters.\"";
        var extraArgs = $"\"MinLength\", {minExpr}, \"MaxLength\", {maxExpr}, \"TotalLength\", {localName}!.Length";
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "LengthValidator", failureType, extraArgs, cascadeStopStatement);
    }

    private static void EmitMinimumLength(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        string? cascadeStopStatement)
    {
        var minExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsMinimumLength({localName}, {minExpr})";
        var displayPart = FormatDisplayNameForInterpolation(validator, propRule, localName);
        var messageExpr = $"$\"The length of '{displayPart}' must be at least {{{minExpr}}} characters. You entered {{{localName}!.Length}} characters.\"";
        var extraArgs = $"\"MinLength\", {minExpr}, \"MaxLength\", -1, \"TotalLength\", {localName}!.Length";
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "MinimumLengthValidator", failureType, extraArgs, cascadeStopStatement);
    }

    private static void EmitMaximumLength(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        string? cascadeStopStatement)
    {
        var maxExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsMaximumLength({localName}, {maxExpr})";
        var displayPart = FormatDisplayNameForInterpolation(validator, propRule, localName);
        var messageExpr = $"$\"The length of '{displayPart}' must be {{{maxExpr}}} characters or fewer. You entered {{{localName}!.Length}} characters.\"";
        var extraArgs = $"\"MinLength\", 0, \"MaxLength\", {maxExpr}, \"TotalLength\", {localName}!.Length";
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "MaximumLengthValidator", failureType, extraArgs, cascadeStopStatement);
    }

    private static void EmitExactLength(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        string? cascadeStopStatement)
    {
        var exactExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var condition = $"global::AotValidation.Internal.RangeValidationHelpers.FailsExactLength({localName}, {exactExpr})";
        var displayPart = FormatDisplayNameForInterpolation(validator, propRule, localName);
        var messageExpr = $"$\"'{displayPart}' must be {{{exactExpr}}} characters in length. You entered {{{localName}!.Length}} characters.\"";
        var extraArgs = $"\"MinLength\", {exactExpr}, \"MaxLength\", {exactExpr}, \"TotalLength\", {localName}!.Length";
        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, "ExactLengthValidator", failureType, extraArgs, cascadeStopStatement);
    }

    private static void EmitBetween(
        StringBuilder sb,
        string indent,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string failureType,
        Dictionary<string, string> hoistedNames,
        bool isInclusive,
        string? cascadeStopStatement)
    {
        var fromExpr = ResolveOperandExpression(rule.FirstOperand!, hoistedNames);
        var toExpr = ResolveOperandExpression(rule.SecondOperand!, hoistedNames);
        var comparerExpr = rule.ComparerOperand is not null
            ? ResolveOperandExpression(rule.ComparerOperand, hoistedNames)
            : null;

        var condition = BuildBetweenCondition(propRule, localName, fromExpr, toExpr, comparerExpr, isInclusive);
        var displayPart = FormatDisplayNameForInterpolation(validator, propRule, localName);
        var suffix = isInclusive ? string.Empty : " (exclusive)";
        var messageExpr = $"$\"'{displayPart}' must be between {{({fromExpr})}} and {{({toExpr})}}{suffix}. You entered {{{localName}}}.\"";
        var errorCode = isInclusive ? "InclusiveBetweenValidator" : "ExclusiveBetweenValidator";
        var extraArgs = $"\"From\", ({fromExpr}), \"To\", ({toExpr})";

        EmitConditionalFailure(sb, indent, condition, validator, propRule, rule, localName, messageExpr, errorCode, failureType, extraArgs, cascadeStopStatement);
    }

    private static string BuildSimpleDefaultMessage(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        string localName,
        string suffix)
    {
        if (FailureEmitter.HasStaticDisplayName(propRule, out var staticDisplay))
        {
            return FormatStringLiteral($"'{staticDisplay}' {suffix}");
        }

        var displayExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, localName);
        return $"$\"'{{({displayExpr})}}' {suffix}\"";
    }

    private static string FormatDisplayNameForInterpolation(
        ValidatorModel validator,
        PropertyRuleModel propRule,
        string localName)
    {
        if (FailureEmitter.HasStaticDisplayName(propRule, out var staticDisplay))
        {
            return EscapeInterpolatedText(staticDisplay);
        }

        var displayExpr = FailureEmitter.GetDisplayNameExpression(validator, propRule, localName);
        return $"{{({displayExpr})}}";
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
        string indent,
        string condition,
        ValidatorModel validator,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string localName,
        string messageExpression,
        string defaultErrorCode,
        string failureType,
        string? extraFormatArgs,
        string? cascadeStopStatement)
    {
        sb.Append(indent).AppendLine($"if ({condition})");
        sb.Append(indent).AppendLine("{");
        FailureEmitter.EmitFailure(
            sb,
            indent + "    ",
            validator,
            propRule,
            rule,
            localName,
            messageExpression,
            defaultErrorCode,
            failureType,
            extraFormatArgs,
            cascadeStopStatement);
        sb.Append(indent).AppendLine("}");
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
