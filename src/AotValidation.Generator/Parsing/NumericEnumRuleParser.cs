using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

/// <summary>
/// Parses <c>PrecisionScale</c>, <c>IsInEnum</c>, and <c>IsEnumName</c> rule invocations into value-equatable models.
/// </summary>
internal static class NumericEnumRuleParser
{
    public static bool IsNumericEnumRuleMethod(string methodName)
    {
        return string.Equals(methodName, "PrecisionScale", StringComparison.Ordinal) ||
            string.Equals(methodName, "IsInEnum", StringComparison.Ordinal) ||
            string.Equals(methodName, "IsEnumName", StringComparison.Ordinal);
    }

    public static bool TryParse(
        InvocationExpressionSyntax call,
        string methodName,
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;
        var args = call.ArgumentList.Arguments;

        return methodName switch
        {
            "PrecisionScale" => TryParsePrecisionScale(args, semanticModel, ct, out ruleCall),
            "IsInEnum" when args.Count == 0 => TryParseIsInEnum(propertyType, out ruleCall),
            "IsEnumName" => TryParseIsEnumName(args, semanticModel, ct, out ruleCall),
            _ => false,
        };
    }

    private static bool TryParsePrecisionScale(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        if (args.Count != 3)
        {
            return false;
        }

        var precisionConst = semanticModel.GetConstantValue(args[0].Expression, ct);
        var scaleConst = semanticModel.GetConstantValue(args[1].Expression, ct);
        var ignoreConst = semanticModel.GetConstantValue(args[2].Expression, ct);

        if (!precisionConst.HasValue || precisionConst.Value is not int precision ||
            !scaleConst.HasValue || scaleConst.Value is not int scale ||
            !ignoreConst.HasValue || ignoreConst.Value is not bool ignoreTrailingZeros)
        {
            return false;
        }

        if (scale < 0 || precision < 0 || precision < scale)
        {
            return false;
        }

        ruleCall = new RuleCallModel(
            RuleKind.PrecisionScale,
            null,
            null,
            null,
            NumericEnum: new NumericEnumRuleModel(
                precision,
                scale,
                ignoreTrailingZeros,
                null,
                null,
                false,
                false,
                false,
                EquatableArray<string>.Empty,
                EquatableArray<ulong>.Empty));
        return true;
    }

    private static bool TryParseIsInEnum(ITypeSymbol propertyType, out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        var enumType = UnwrapNullable(propertyType) as INamedTypeSymbol;
        if (enumType is null || enumType.TypeKind != TypeKind.Enum)
        {
            return false;
        }

        var underlyingType = enumType.EnumUnderlyingType;
        var underlyingKeyword = GetUnderlyingTypeKeyword(underlyingType);
        if (underlyingKeyword is null)
        {
            return false;
        }

        var isFlags = HasFlagsAttribute(enumType);
        var enumFqn = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        ExtractEnumMembers(enumType, out var distinctNames, out var distinctRawValues, out var hasZero);

        ruleCall = new RuleCallModel(
            RuleKind.IsInEnum,
            null,
            null,
            null,
            NumericEnum: new NumericEnumRuleModel(
                0,
                0,
                false,
                enumFqn,
                underlyingKeyword,
                isFlags,
                hasZero,
                true,
                distinctNames.Count == 0 ? EquatableArray<string>.Empty : new EquatableArray<string>(distinctNames.ToArray()),
                distinctRawValues.Count == 0 ? EquatableArray<ulong>.Empty : new EquatableArray<ulong>(distinctRawValues.ToArray())));
        return true;
    }

    private static bool TryParseIsEnumName(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        if (args.Count is < 1 or > 2)
        {
            return false;
        }

        if (args[0].Expression is not TypeOfExpressionSyntax typeOfExpr)
        {
            return false;
        }

        var typeInfo = semanticModel.GetTypeInfo(typeOfExpr.Type, ct);
        if (typeInfo.Type is not INamedTypeSymbol enumType || enumType.TypeKind != TypeKind.Enum)
        {
            return false;
        }

        var caseSensitive = true;
        if (args.Count == 2)
        {
            var caseConst = semanticModel.GetConstantValue(args[1].Expression, ct);
            if (!caseConst.HasValue || caseConst.Value is not bool cs)
            {
                return false;
            }

            caseSensitive = cs;
        }

        var names = new List<string>();
        foreach (var member in enumType.GetMembers())
        {
            if (member is IFieldSymbol field && field.HasConstantValue && !field.IsImplicitlyDeclared)
            {
                names.Add(field.Name);
            }
        }

        var enumFqn = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        ruleCall = new RuleCallModel(
            RuleKind.IsEnumName,
            null,
            null,
            null,
            NumericEnum: new NumericEnumRuleModel(
                0,
                0,
                false,
                enumFqn,
                null,
                false,
                false,
                caseSensitive,
                names.Count == 0 ? EquatableArray<string>.Empty : new EquatableArray<string>(names.ToArray()),
                EquatableArray<ulong>.Empty));
        return true;
    }

    private static ITypeSymbol UnwrapNullable(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol named &&
            named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
            named.TypeArguments.Length == 1)
        {
            return named.TypeArguments[0];
        }

        return type;
    }

    private static bool HasFlagsAttribute(INamedTypeSymbol enumType)
    {
        return enumType.GetAttributes()
            .Select(static attr => attr.AttributeClass)
            .Any(static attrClass =>
                attrClass is not null &&
                string.Equals(attrClass.Name, "FlagsAttribute", StringComparison.Ordinal) &&
                string.Equals(attrClass.ContainingNamespace?.ToDisplayString(), "System", StringComparison.Ordinal));
    }

    private static string? GetUnderlyingTypeKeyword(INamedTypeSymbol? underlyingType)
    {
        if (underlyingType is null)
        {
            return null;
        }

        return underlyingType.SpecialType switch
        {
            SpecialType.System_SByte => "sbyte",
            SpecialType.System_Byte => "byte",
            SpecialType.System_Int16 => "short",
            SpecialType.System_UInt16 => "ushort",
            SpecialType.System_Int32 => "int",
            SpecialType.System_UInt32 => "uint",
            SpecialType.System_Int64 => "long",
            SpecialType.System_UInt64 => "ulong",
            _ => null,
        };
    }

    private static void ExtractEnumMembers(
        INamedTypeSymbol enumType,
        out List<string> distinctNames,
        out List<ulong> distinctRawValues,
        out bool hasZero)
    {
        distinctNames = new List<string>();
        distinctRawValues = new List<ulong>();
        hasZero = false;

        var seenValues = new HashSet<ulong>();
        foreach (var member in enumType.GetMembers())
        {
            if (member is not IFieldSymbol field || !field.HasConstantValue || field.IsImplicitlyDeclared)
            {
                continue;
            }

            var raw = ToUInt64Raw(field.ConstantValue);
            if (raw == 0UL)
            {
                hasZero = true;
            }

            if (seenValues.Add(raw))
            {
                distinctNames.Add(field.Name);
                if (raw != 0UL)
                {
                    distinctRawValues.Add(raw);
                }
            }
        }
    }

    private static ulong ToUInt64Raw(object? constantValue)
    {
        return constantValue switch
        {
            sbyte v => unchecked((ulong)v),
            byte v => v,
            short v => unchecked((ulong)v),
            ushort v => v,
            int v => unchecked((ulong)v),
            uint v => v,
            long v => unchecked((ulong)v),
            ulong v => v,
            _ => 0UL,
        };
    }
}
