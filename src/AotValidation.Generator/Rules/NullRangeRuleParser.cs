using System.Globalization;
using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Rules;

/// <summary>
/// Parses <c>RuleFor</c> target expressions and nullability/emptiness/length/range rule calls into value-equatable models.
/// </summary>
internal static class NullRangeRuleParser
{
    private static readonly SymbolDisplayFormat NullableFullyQualifiedFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    internal readonly struct PropertyTargetInfo
    {
        public PropertyTargetInfo(
            string propertyName,
            string displayName,
            string valueAccessExpression,
            PropertyTypeKind typeKind,
            string typeFullyQualifiedName,
            string? elementOrUnderlyingTypeName,
            bool supportsDirectComparison,
            ITypeSymbol leafType)
        {
            PropertyName = propertyName;
            DisplayName = displayName;
            ValueAccessExpression = valueAccessExpression;
            TypeKind = typeKind;
            TypeFullyQualifiedName = typeFullyQualifiedName;
            ElementOrUnderlyingTypeName = elementOrUnderlyingTypeName;
            SupportsDirectComparison = supportsDirectComparison;
            LeafType = leafType;
        }

        public string PropertyName { get; }

        public string DisplayName { get; }

        public string ValueAccessExpression { get; }

        public PropertyTypeKind TypeKind { get; }

        public string TypeFullyQualifiedName { get; }

        public string? ElementOrUnderlyingTypeName { get; }

        public bool SupportsDirectComparison { get; }

        public ITypeSymbol LeafType { get; }
    }

    public static bool TryParseTargetProperty(
        ExpressionSyntax lambdaExpr,
        SemanticModel semanticModel,
        ITypeSymbol targetType,
        CancellationToken ct,
        out PropertyTargetInfo targetInfo)
    {
        targetInfo = default;

        if (!TryExtractLambda(lambdaExpr, out var paramName, out var body))
        {
            return false;
        }

        if (body is IdentifierNameSyntax id && string.Equals(id.Identifier.ValueText, paramName, StringComparison.Ordinal))
        {
            targetInfo = CreateTargetInfo(string.Empty, "instance", targetType);
            return true;
        }

        if (body is not MemberAccessExpressionSyntax rootMember)
        {
            return false;
        }

        var segments = new List<string>();
        ExpressionSyntax current = rootMember;
        ITypeSymbol? leafType = null;

        while (current is MemberAccessExpressionSyntax ma)
        {
            var symbol = semanticModel.GetSymbolInfo(ma, ct).Symbol;
            if (symbol is IPropertySymbol propSymbol)
            {
                leafType ??= propSymbol.Type;
                segments.Add(propSymbol.Name);
            }
            else if (symbol is IFieldSymbol fieldSymbol)
            {
                leafType ??= fieldSymbol.Type;
                segments.Add(fieldSymbol.Name);
            }
            else
            {
                return false;
            }

            current = ma.Expression;
        }

        if (current is not IdentifierNameSyntax rootId ||
            !string.Equals(rootId.Identifier.ValueText, paramName, StringComparison.Ordinal) ||
            leafType is null ||
            segments.Count == 0)
        {
            return false;
        }

        segments.Reverse();
        var propertyPath = string.Join(".", segments);
        var valueAccess = "instance." + FormatMemberAccessPath(segments, suppressNullOnIntermediates: true);
        targetInfo = CreateTargetInfo(propertyPath, valueAccess, leafType);
        return true;
    }

    public static bool TryParseRuleCall(
        InvocationExpressionSyntax call,
        string methodName,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;
        var args = call.ArgumentList.Arguments;

        switch (methodName)
        {
            case "NotNull" when args.Count == 0:
                ruleCall = new RuleCallModel(RuleKind.NotNull, null, null, null);
                return true;

            case "Null" when args.Count == 0:
                ruleCall = new RuleCallModel(RuleKind.Null, null, null, null);
                return true;

            case "NotEmpty" when args.Count == 0:
                ruleCall = new RuleCallModel(RuleKind.NotEmpty, null, null, null);
                return true;

            case "Empty" when args.Count == 0:
                ruleCall = new RuleCallModel(RuleKind.Empty, null, null, null);
                return true;

            case "Length":
            case "ExactLength":
            case "MinimumLength":
            case "MaximumLength":
                return TryParseLengthRuleCall(methodName, args, semanticModel, ct, out ruleCall);

            case "InclusiveBetween" when args.Count is 2 or 3:
                return TryParseBetweenCall(RuleKind.InclusiveBetween, args, semanticModel, ct, out ruleCall);

            case "ExclusiveBetween" when args.Count is 2 or 3:
                return TryParseBetweenCall(RuleKind.ExclusiveBetween, args, semanticModel, ct, out ruleCall);

            default:
                return false;
        }
    }

    private static bool TryParseLengthRuleCall(
        string methodName,
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        if (string.Equals(methodName, "Length", StringComparison.Ordinal) && args.Count == 2)
        {
            if (TryParseIntOrPropertyOperand(args[0].Expression, semanticModel, ct, out var minOp) &&
                TryParseIntOrPropertyOperand(args[1].Expression, semanticModel, ct, out var maxOp))
            {
                ruleCall = new RuleCallModel(RuleKind.Length, minOp, maxOp, null);
                return true;
            }

            return false;
        }

        if (args.Count != 1 || !TryParseIntOrPropertyOperand(args[0].Expression, semanticModel, ct, out var singleOp))
        {
            return false;
        }

        var kind = methodName switch
        {
            "Length" or "ExactLength" => RuleKind.ExactLength,
            "MinimumLength" => RuleKind.MinimumLength,
            "MaximumLength" => RuleKind.MaximumLength,
            _ => (RuleKind?)null,
        };

        if (kind is null)
        {
            return false;
        }

        ruleCall = new RuleCallModel(kind.Value, singleOp, null, null);
        return true;
    }

    private static bool TryParseBetweenCall(
        RuleKind kind,
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        if (!TryParseStaticOperand(args[0].Expression, semanticModel, ct, out var fromOp) ||
            !TryParseStaticOperand(args[1].Expression, semanticModel, ct, out var toOp))
        {
            return false;
        }

        RuleOperand? comparerOp = null;
        if (args.Count == 3 && !TryParseStaticOperand(args[2].Expression, semanticModel, ct, out comparerOp))
        {
            return false;
        }

        ruleCall = new RuleCallModel(kind, fromOp, toOp, comparerOp);
        return true;
    }

    private static bool TryParseIntOrPropertyOperand(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleOperand? operand)
    {
        operand = null;

        var constant = semanticModel.GetConstantValue(expr, ct);
        if (constant.HasValue && constant.Value is int intVal)
        {
            operand = new RuleOperand(OperandKind.Constant, FormatInt32(intVal), "int");
            return true;
        }

        if (TryExtractLambda(expr, out var paramName, out var body) &&
            TryExtractPropertyPath(body, paramName, semanticModel, ct, out var propPath))
        {
            operand = new RuleOperand(OperandKind.Property, propPath, "int");
            return true;
        }

        return false;
    }

    private static bool TryParseStaticOperand(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleOperand? operand)
    {
        operand = null;

        var typeInfo = semanticModel.GetTypeInfo(expr, ct);
        var effectiveType = typeInfo.ConvertedType ?? typeInfo.Type;

        var constant = semanticModel.GetConstantValue(expr, ct);
        if (constant.HasValue)
        {
            var literal = FormatConstantLiteral(constant.Value, effectiveType);
            if (literal is null)
            {
                return false;
            }

            var typeFqn = effectiveType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) ?? "object";
            operand = new RuleOperand(OperandKind.Constant, literal, typeFqn);
            return true;
        }

        if (expr is DefaultExpressionSyntax ||
            (expr is LiteralExpressionSyntax lit && lit.IsKind(SyntaxKind.DefaultLiteralExpression)))
        {
            if (effectiveType is null || !IsAccessibleFromGeneratedCode(effectiveType))
            {
                return false;
            }

            var typeFqn = effectiveType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            operand = new RuleOperand(OperandKind.StaticExpr, $"default({typeFqn})", typeFqn);
            return true;
        }

        if (expr is MemberAccessExpressionSyntax or IdentifierNameSyntax)
        {
            return TryParseStaticMemberOperand(expr, semanticModel, ct, out operand);
        }

        if (expr is BaseObjectCreationExpressionSyntax creation)
        {
            return TryParseObjectCreationOperand(creation, typeInfo.Type, semanticModel, ct, out operand);
        }

        return false;
    }

    private static bool TryParseStaticMemberOperand(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleOperand? operand)
    {
        operand = null;
        var symbol = semanticModel.GetSymbolInfo(expr, ct).Symbol;
        if (symbol is IFieldSymbol { IsStatic: true } fieldSym &&
            IsSymbolAccessibleFromGeneratedCode(fieldSym))
        {
            var containingFqn = fieldSym.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var fieldTypeFqn = fieldSym.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            operand = new RuleOperand(OperandKind.StaticExpr, $"{containingFqn}.{fieldSym.Name}", fieldTypeFqn);
            return true;
        }

        if (symbol is IPropertySymbol { IsStatic: true } propSym &&
            IsSymbolAccessibleFromGeneratedCode(propSym))
        {
            var containingFqn = propSym.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var propTypeFqn = propSym.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            operand = new RuleOperand(OperandKind.StaticExpr, $"{containingFqn}.{propSym.Name}", propTypeFqn);
            return true;
        }

        return false;
    }

    private static bool TryParseObjectCreationOperand(
        BaseObjectCreationExpressionSyntax creation,
        ITypeSymbol? createdType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleOperand? operand)
    {
        operand = null;
        if (createdType is null || !IsAccessibleFromGeneratedCode(createdType))
        {
            return false;
        }

        var createdTypeFqn = createdType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var sb = new StringBuilder();
        sb.Append("new ");
        sb.Append(createdTypeFqn);
        sb.Append('(');

        if (!TryAppendObjectCreationArgs(sb, creation.ArgumentList, semanticModel, ct))
        {
            return false;
        }

        sb.Append(')');

        if (!TryAppendObjectInitializer(sb, creation.Initializer, semanticModel, ct))
        {
            return false;
        }

        var kind = createdType.IsValueType ? OperandKind.StaticExpr : OperandKind.HoistedStatic;
        operand = new RuleOperand(kind, sb.ToString(), createdTypeFqn);
        return true;
    }

    private static bool TryAppendObjectCreationArgs(
        StringBuilder sb,
        ArgumentListSyntax? argList,
        SemanticModel semanticModel,
        CancellationToken ct)
    {
        if (argList is null)
        {
            return true;
        }

        for (var i = 0; i < argList.Arguments.Count; i++)
        {
            var arg = argList.Arguments[i];
            if (arg.RefKindKeyword.RawKind != 0 ||
                !TryParseStaticOperand(arg.Expression, semanticModel, ct, out var argOp))
            {
                return false;
            }

            if (i > 0)
            {
                sb.Append(", ");
            }

            if (arg.NameColon is not null)
            {
                sb.Append(arg.NameColon.Name.Identifier.ValueText);
                sb.Append(": ");
            }

            sb.Append(argOp!.Expression);
        }

        return true;
    }

    private static bool TryAppendObjectInitializer(
        StringBuilder sb,
        InitializerExpressionSyntax? initializer,
        SemanticModel semanticModel,
        CancellationToken ct)
    {
        if (initializer is null)
        {
            return true;
        }

        if (!initializer.IsKind(SyntaxKind.ObjectInitializerExpression))
        {
            return false;
        }

        sb.Append(" { ");
        for (var i = 0; i < initializer.Expressions.Count; i++)
        {
            if (initializer.Expressions[i] is not AssignmentExpressionSyntax assign ||
                assign.Left is not IdentifierNameSyntax leftId ||
                !TryParseStaticOperand(assign.Right, semanticModel, ct, out var rhsOp))
            {
                return false;
            }

            if (i > 0)
            {
                sb.Append(", ");
            }

            sb.Append(leftId.Identifier.ValueText);
            sb.Append(" = ");
            sb.Append(rhsOp!.Expression);
        }

        sb.Append(" }");
        return true;
    }

    private static string? FormatConstantLiteral(object? value, ITypeSymbol? targetType)
    {
        if (value is null)
        {
            return "null";
        }

        if (targetType is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            var enumFqn = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var underlying = FormatPrimitiveValue(value);
            return underlying is null ? null : $"({enumFqn}){underlying}";
        }

        if (targetType is not null && targetType.SpecialType != SpecialType.None)
        {
            var converted = TryConvertNumericLiteral(value, targetType.SpecialType);
            if (converted is not null)
            {
                return converted;
            }
        }

        return FormatPrimitiveValue(value);
    }

    private static string? TryConvertNumericLiteral(object value, SpecialType targetSpecialType)
    {
        try
        {
            return targetSpecialType switch
            {
                SpecialType.System_SByte => $"(sbyte){Convert.ToSByte(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)}",
                SpecialType.System_Byte => $"(byte){Convert.ToByte(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)}",
                SpecialType.System_Int16 => $"(short){Convert.ToInt16(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)}",
                SpecialType.System_UInt16 => $"(ushort){Convert.ToUInt16(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)}",
                SpecialType.System_Int32 => FormatInt32(Convert.ToInt32(value, CultureInfo.InvariantCulture)),
                SpecialType.System_UInt32 => Convert.ToUInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "U",
                SpecialType.System_Int64 => FormatInt64(Convert.ToInt64(value, CultureInfo.InvariantCulture)),
                SpecialType.System_UInt64 => Convert.ToUInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "UL",
                SpecialType.System_Single => FormatSingle(Convert.ToSingle(value, CultureInfo.InvariantCulture)),
                SpecialType.System_Double => FormatDouble(Convert.ToDouble(value, CultureInfo.InvariantCulture)),
                SpecialType.System_Decimal => Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "M",
                _ => null,
            };
        }
        catch (OverflowException)
        {
            return null;
        }
        catch (InvalidCastException)
        {
            return null;
        }
    }

    private static string? FormatPrimitiveValue(object value)
    {
        return value switch
        {
            bool b => b ? "true" : "false",
            sbyte sb => $"(sbyte){sb.ToString(CultureInfo.InvariantCulture)}",
            byte by => $"(byte){by.ToString(CultureInfo.InvariantCulture)}",
            short sh => $"(short){sh.ToString(CultureInfo.InvariantCulture)}",
            ushort ush => $"(ushort){ush.ToString(CultureInfo.InvariantCulture)}",
            int i => FormatInt32(i),
            uint ui => ui.ToString(CultureInfo.InvariantCulture) + "U",
            long l => FormatInt64(l),
            ulong ul => ul.ToString(CultureInfo.InvariantCulture) + "UL",
            float f => FormatSingle(f),
            double d => FormatDouble(d),
            decimal dec => dec.ToString(CultureInfo.InvariantCulture) + "M",
            char c => SymbolDisplay.FormatLiteral(c, quote: true),
            string s => SymbolDisplay.FormatLiteral(s, quote: true),
            _ => null,
        };
    }

    private static string FormatInt32(int value)
        => value == int.MinValue ? "int.MinValue" : value.ToString(CultureInfo.InvariantCulture);

    private static string FormatInt64(long value)
        => value == long.MinValue ? "long.MinValue" : value.ToString(CultureInfo.InvariantCulture) + "L";

    private static string FormatSingle(float value)
    {
        if (float.IsNaN(value))
        {
            return "float.NaN";
        }

        if (float.IsPositiveInfinity(value))
        {
            return "float.PositiveInfinity";
        }

        if (float.IsNegativeInfinity(value))
        {
            return "float.NegativeInfinity";
        }

        return value.ToString("R", CultureInfo.InvariantCulture) + "F";
    }

    private static string FormatDouble(double value)
    {
        if (double.IsNaN(value))
        {
            return "double.NaN";
        }

        if (double.IsPositiveInfinity(value))
        {
            return "double.PositiveInfinity";
        }

        if (double.IsNegativeInfinity(value))
        {
            return "double.NegativeInfinity";
        }

        return value.ToString("R", CultureInfo.InvariantCulture) + "D";
    }

    private static bool TryExtractLambda(ExpressionSyntax expr, out string paramName, out CSharpSyntaxNode body)
    {
        if (expr is SimpleLambdaExpressionSyntax simple)
        {
            paramName = simple.Parameter.Identifier.ValueText;
            body = simple.Body;
            return true;
        }

        if (expr is ParenthesizedLambdaExpressionSyntax paren && paren.ParameterList.Parameters.Count == 1)
        {
            paramName = paren.ParameterList.Parameters[0].Identifier.ValueText;
            body = paren.Body;
            return true;
        }

        paramName = string.Empty;
        body = expr;
        return false;
    }

    private static bool TryExtractPropertyPath(
        CSharpSyntaxNode body,
        string paramName,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string propPath)
    {
        propPath = string.Empty;
        if (body is not MemberAccessExpressionSyntax rootMember)
        {
            return false;
        }

        var segments = new List<string>();
        ExpressionSyntax current = rootMember;
        while (current is MemberAccessExpressionSyntax ma)
        {
            var sym = semanticModel.GetSymbolInfo(ma, ct).Symbol;
            if (sym is IPropertySymbol p)
            {
                segments.Add(p.Name);
            }
            else if (sym is IFieldSymbol f)
            {
                segments.Add(f.Name);
            }
            else
            {
                return false;
            }

            current = ma.Expression;
        }

        if (current is not IdentifierNameSyntax rootId ||
            !string.Equals(rootId.Identifier.ValueText, paramName, StringComparison.Ordinal) ||
            segments.Count == 0)
        {
            return false;
        }

        segments.Reverse();
        propPath = FormatMemberAccessPath(segments);
        return true;
    }

    private static string FormatMemberAccessPath(List<string> segments, bool suppressNullOnIntermediates = false)
    {
        var escaped = new string[segments.Count];
        for (var i = 0; i < segments.Count; i++)
        {
            var segment = SyntaxFacts.GetKeywordKind(segments[i]) != SyntaxKind.None
                ? "@" + segments[i]
                : segments[i];
            if (suppressNullOnIntermediates && i < segments.Count - 1)
            {
                segment += "!";
            }

            escaped[i] = segment;
        }

        return string.Join(".", escaped);
    }

    private static bool IsAccessibleFromGeneratedCode(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol arr)
        {
            return IsAccessibleFromGeneratedCode(arr.ElementType);
        }

        if (type is INamedTypeSymbol named)
        {
            foreach (var typeArg in named.TypeArguments)
            {
                if (!IsAccessibleFromGeneratedCode(typeArg))
                {
                    return false;
                }
            }
        }

        return IsSymbolAccessibleFromGeneratedCode(type);
    }

    private static bool IsSymbolAccessibleFromGeneratedCode(ISymbol symbol)
    {
        var current = symbol;
        while (current is not null && current is not INamespaceSymbol)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
            {
                return false;
            }

            current = current.ContainingType;
        }

        return true;
    }

    private static PropertyTargetInfo CreateTargetInfo(string propertyName, string valueAccess, ITypeSymbol type)
    {
        var displayName = PropertyNameFormatter.SplitPascalCase(propertyName);
        var typeFqn = type.ToDisplayString(NullableFullyQualifiedFormat);
        var (kind, elementOrUnderlying, supportsDirectComparison) = ClassifyType(type);

        return new PropertyTargetInfo(
            propertyName,
            displayName,
            valueAccess,
            kind,
            typeFqn,
            elementOrUnderlying,
            supportsDirectComparison,
            type);
    }

    private static (PropertyTypeKind Kind, string? ElementOrUnderlying, bool SupportsDirectComparison) ClassifyType(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String)
        {
            return (PropertyTypeKind.String, null, false);
        }

        if (type.SpecialType == SpecialType.System_Object)
        {
            return (PropertyTypeKind.Object, null, false);
        }

        if (type is IArrayTypeSymbol arrayType)
        {
            return (PropertyTypeKind.Array, arrayType.ElementType.ToDisplayString(NullableFullyQualifiedFormat), false);
        }

        return type.IsValueType
            ? ClassifyValueType(type)
            : ClassifyReferenceType(type);
    }

    private static (PropertyTypeKind Kind, string? ElementOrUnderlying, bool SupportsDirectComparison) ClassifyValueType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableType)
        {
            var underlying = nullableType.TypeArguments[0];
            var underlyingFqn = underlying.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            if (underlying.TypeKind == TypeKind.Enum)
            {
                return (PropertyTypeKind.NullableEnum, underlyingFqn, false);
            }

            if (IsPrimitiveSpecialType(underlying.SpecialType))
            {
                return (PropertyTypeKind.NullablePrimitive, underlyingFqn, SupportsDirectRangeOperators(underlying.SpecialType));
            }

            return (PropertyTypeKind.NullableOtherValueType, underlyingFqn, false);
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return (PropertyTypeKind.EnumValueType, null, false);
        }

        if (IsPrimitiveSpecialType(type.SpecialType))
        {
            return (PropertyTypeKind.PrimitiveValueType, null, SupportsDirectRangeOperators(type.SpecialType));
        }

        return (PropertyTypeKind.OtherValueType, null, false);
    }

    private static (PropertyTypeKind Kind, string? ElementOrUnderlying, bool SupportsDirectComparison) ClassifyReferenceType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol namedType &&
            string.Equals(namedType.OriginalDefinition.ToDisplayString(), "System.Collections.Generic.List<T>", StringComparison.Ordinal))
        {
            return (PropertyTypeKind.List, namedType.TypeArguments[0].ToDisplayString(NullableFullyQualifiedFormat), false);
        }

        var genericCollectionElement = FindGenericInterfaceArg(type, "System.Collections.Generic.ICollection<T>");
        if (genericCollectionElement is not null)
        {
            return (PropertyTypeKind.GenericCollection, genericCollectionElement, false);
        }

        var readOnlyCollectionElement = FindGenericInterfaceArg(type, "System.Collections.Generic.IReadOnlyCollection<T>");
        if (readOnlyCollectionElement is not null)
        {
            return (PropertyTypeKind.ReadOnlyCollection, readOnlyCollectionElement, false);
        }

        if (ImplementsInterface(type, "System.Collections.ICollection"))
        {
            return (PropertyTypeKind.NonGenericCollection, null, false);
        }

        var genericEnumerableElement = FindGenericInterfaceArg(type, "System.Collections.Generic.IEnumerable<T>");
        if (genericEnumerableElement is not null)
        {
            return (PropertyTypeKind.GenericEnumerable, genericEnumerableElement, false);
        }

        if (ImplementsInterface(type, "System.Collections.IEnumerable"))
        {
            return (PropertyTypeKind.NonGenericEnumerable, null, false);
        }

        return (PropertyTypeKind.Reference, null, false);
    }

    private static string? FindGenericInterfaceArg(ITypeSymbol type, string interfaceDisplayName)
    {
        if (type is INamedTypeSymbol named &&
            named.IsGenericType &&
            string.Equals(named.OriginalDefinition.ToDisplayString(), interfaceDisplayName, StringComparison.Ordinal))
        {
            return named.TypeArguments[0].ToDisplayString(NullableFullyQualifiedFormat);
        }

        var match = type.AllInterfaces.FirstOrDefault(iface =>
            iface.IsGenericType &&
            string.Equals(iface.OriginalDefinition.ToDisplayString(), interfaceDisplayName, StringComparison.Ordinal));

        return match?.TypeArguments[0].ToDisplayString(NullableFullyQualifiedFormat);
    }

    private static bool ImplementsInterface(ITypeSymbol type, string interfaceDisplayName)
    {
        var normalized = type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        if (string.Equals(normalized.ToDisplayString(), interfaceDisplayName, StringComparison.Ordinal))
        {
            return true;
        }

        return type.AllInterfaces.Any(iface =>
            string.Equals(iface.ToDisplayString(), interfaceDisplayName, StringComparison.Ordinal));
    }

    private static bool IsPrimitiveSpecialType(SpecialType specialType)
    {
        return specialType is SpecialType.System_Boolean
            or SpecialType.System_Char
            or SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64
            or SpecialType.System_IntPtr
            or SpecialType.System_UIntPtr
            or SpecialType.System_Single
            or SpecialType.System_Double
            or SpecialType.System_Decimal;
    }

    private static bool SupportsDirectRangeOperators(SpecialType specialType)
    {
        return specialType is SpecialType.System_Char
            or SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64
            or SpecialType.System_IntPtr
            or SpecialType.System_UIntPtr
            or SpecialType.System_Single
            or SpecialType.System_Double
            or SpecialType.System_Decimal;
    }
}
