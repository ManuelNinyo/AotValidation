using System.Globalization;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

/// <summary>
/// Parses equality and ordered comparison rules (Equal, NotEqual, GreaterThan,
/// GreaterThanOrEqualTo, LessThan, LessThanOrEqualTo) into value-equatable models.
/// </summary>
internal static class ComparisonRuleParser
{
    public static bool IsComparisonRuleMethod(string methodName)
    {
        return methodName is "Equal"
            or "NotEqual"
            or "GreaterThan"
            or "GreaterThanOrEqualTo"
            or "LessThan"
            or "LessThanOrEqualTo";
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

        if (!TryMapRuleKind(methodName, out var kind))
        {
            return false;
        }

        var isEqualityRule = kind is RuleKind.Equal or RuleKind.NotEqual;
        if (!TryExtractArguments(call.ArgumentList.Arguments, isEqualityRule, out var operandExpr, out var comparerExpr))
        {
            return false;
        }

        var propIsNullableValueType = TryUnwrapNullableValueType(propertyType, out var nonNullablePropType);
        if (!TryParseOperand(
                operandExpr!,
                nonNullablePropType,
                propIsNullableValueType,
                semanticModel,
                ct,
                out var operandKind,
                out var formattedOperand,
                out var staticMessageLiteral,
                out var operandIsNullableValueType))
        {
            return false;
        }

        string? formattedComparer = null;
        string? comparerTypeFqn = null;
        var comparerRequiresStaticField = false;

        if (comparerExpr is not null &&
            !TryParseComparer(comparerExpr, semanticModel, ct, out formattedComparer, out comparerTypeFqn, out comparerRequiresStaticField))
        {
            return false;
        }

        var comparisonModel = new ComparisonRuleModel(
            OperandKind: operandKind,
            OperandExpression: formattedOperand,
            StaticMessageLiteral: staticMessageLiteral,
            PropertyIsNullableValueType: propIsNullableValueType,
            OperandIsNullableValueType: operandIsNullableValueType,
            NonNullablePropertyTypeFqn: nonNullablePropType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            Strategy: DetermineStrategy(kind, nonNullablePropType, formattedComparer is not null),
            ComparerExpression: formattedComparer,
            ComparerTypeFqn: comparerTypeFqn,
            ComparerRequiresStaticField: comparerRequiresStaticField);

        ruleCall = new RuleCallModel(kind, null, null, null, comparisonModel);
        return true;
    }

    private static bool TryMapRuleKind(string methodName, out RuleKind kind)
    {
        switch (methodName)
        {
            case "Equal":
                kind = RuleKind.Equal;
                return true;
            case "NotEqual":
                kind = RuleKind.NotEqual;
                return true;
            case "GreaterThan":
                kind = RuleKind.GreaterThan;
                return true;
            case "GreaterThanOrEqualTo":
                kind = RuleKind.GreaterThanOrEqualTo;
                return true;
            case "LessThan":
                kind = RuleKind.LessThan;
                return true;
            case "LessThanOrEqualTo":
                kind = RuleKind.LessThanOrEqualTo;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    private static bool TryExtractArguments(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        bool allowComparer,
        out ExpressionSyntax? operandExpr,
        out ExpressionSyntax? comparerExpr)
    {
        operandExpr = null;
        comparerExpr = null;

        if (arguments.Count == 0 || arguments.Count > (allowComparer ? 2 : 1))
        {
            return false;
        }

        if (arguments.Count == 1)
        {
            var arg = arguments[0];
            if (arg.NameColon is not null &&
                string.Equals(arg.NameColon.Name.Identifier.ValueText, "comparer", StringComparison.Ordinal))
            {
                return false;
            }

            operandExpr = arg.Expression;
            return true;
        }

        // Two arguments (only for Equal / NotEqual).
        var first = arguments[0];
        var second = arguments[1];

        if (first.NameColon is not null &&
            string.Equals(first.NameColon.Name.Identifier.ValueText, "comparer", StringComparison.Ordinal))
        {
            comparerExpr = first.Expression;
            operandExpr = second.Expression;
            return true;
        }

        operandExpr = first.Expression;
        comparerExpr = second.Expression;
        return true;
    }

    private static bool TryParseOperand(
        ExpressionSyntax operandExpr,
        ITypeSymbol nonNullablePropType,
        bool propIsNullableValueType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out ComparisonOperandKind operandKind,
        out string formattedOperand,
        out string? staticMessageLiteral,
        out bool operandIsNullableValueType)
    {
        operandKind = ComparisonOperandKind.StaticExpression;
        formattedOperand = string.Empty;
        staticMessageLiteral = null;
        operandIsNullableValueType = false;

        if (TryParsePropertyLambda(operandExpr, semanticModel, ct, out var memberName, out var memberIsNullableValueType))
        {
            operandKind = ComparisonOperandKind.Property;
            formattedOperand = memberName;
            operandIsNullableValueType = memberIsNullableValueType;
            return true;
        }

        if (TryParseStaticExpression(
                operandExpr,
                nonNullablePropType,
                propIsNullableValueType,
                semanticModel,
                ct,
                out formattedOperand,
                out staticMessageLiteral,
                out operandIsNullableValueType))
        {
            operandKind = ComparisonOperandKind.StaticExpression;
            return true;
        }

        return false;
    }

    private static bool TryParsePropertyLambda(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string memberName,
        out bool memberIsNullableValueType)
    {
        memberName = string.Empty;
        memberIsNullableValueType = false;

        ParameterSyntax? paramSyntax;
        CSharpSyntaxNode? body;

        if (expr is SimpleLambdaExpressionSyntax simpleLambda)
        {
            paramSyntax = simpleLambda.Parameter;
            body = simpleLambda.Body;
        }
        else if (expr is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenLambda)
        {
            paramSyntax = parenLambda.ParameterList.Parameters[0];
            body = parenLambda.Body;
        }
        else
        {
            return false;
        }

        if (body is not MemberAccessExpressionSyntax memberAccess)
        {
            return false;
        }

        var paramSymbol = semanticModel.GetDeclaredSymbol(paramSyntax, ct);
        var receiverSymbol = semanticModel.GetSymbolInfo(memberAccess.Expression, ct).Symbol;
        if (paramSymbol is null || !SymbolEqualityComparer.Default.Equals(paramSymbol, receiverSymbol))
        {
            return false;
        }

        var memberSymbol = semanticModel.GetSymbolInfo(memberAccess, ct).Symbol;
        if (memberSymbol is IPropertySymbol propSym &&
            propSym.GetMethod is not null &&
            IsAccessibleFromCompilation(propSym.GetMethod, semanticModel.Compilation))
        {
            memberName = propSym.Name;
            memberIsNullableValueType = TryUnwrapNullableValueType(propSym.Type, out _);
            return true;
        }

        if (memberSymbol is IFieldSymbol fieldSym &&
            IsAccessibleFromCompilation(fieldSym, semanticModel.Compilation))
        {
            memberName = fieldSym.Name;
            memberIsNullableValueType = TryUnwrapNullableValueType(fieldSym.Type, out _);
            return true;
        }

        return false;
    }

    private static bool TryParseStaticExpression(
        ExpressionSyntax expr,
        ITypeSymbol nonNullableTargetType,
        bool targetIsNullableValueType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string formattedExpression,
        out string? staticMessageLiteral,
        out bool exprIsNullableValueType)
    {
        formattedExpression = string.Empty;
        staticMessageLiteral = null;
        exprIsNullableValueType = false;

        var typeInfo = semanticModel.GetTypeInfo(expr, ct);
        var effectiveType = typeInfo.ConvertedType ?? typeInfo.Type;
        if (effectiveType is not null)
        {
            exprIsNullableValueType = TryUnwrapNullableValueType(effectiveType, out _);
        }

        if (TryFormatNullOrDefault(
                expr,
                nonNullableTargetType,
                targetIsNullableValueType,
                effectiveType,
                semanticModel,
                ct,
                ref exprIsNullableValueType,
                out formattedExpression,
                out staticMessageLiteral))
        {
            return true;
        }

        var constant = semanticModel.GetConstantValue(expr, ct);
        if (constant.HasValue)
        {
            if (constant.Value is null)
            {
                formattedExpression = "null";
                staticMessageLiteral = string.Empty;
                return true;
            }

            if (TryFormatConstant(constant.Value, nonNullableTargetType, out formattedExpression, out staticMessageLiteral))
            {
                exprIsNullableValueType = false;
                return true;
            }
        }

        if (TryParseAccessibleStaticMember(expr, semanticModel, ct, out var staticMemberExpr, out var staticMemberType))
        {
            formattedExpression = staticMemberExpr;
            exprIsNullableValueType = staticMemberType is not null && TryUnwrapNullableValueType(staticMemberType, out _);
            return true;
        }

        if (TryParseStaticObjectCreation(expr, semanticModel, ct, out var creationExpr, out var createdType))
        {
            formattedExpression = creationExpr;
            exprIsNullableValueType = createdType is not null && TryUnwrapNullableValueType(createdType, out _);
            return true;
        }

        return false;
    }

    private static bool TryFormatNullOrDefault(
        ExpressionSyntax expr,
        ITypeSymbol nonNullableTargetType,
        bool targetIsNullableValueType,
        ITypeSymbol? effectiveType,
        SemanticModel semanticModel,
        CancellationToken ct,
        ref bool exprIsNullableValueType,
        out string formattedExpression,
        out string? staticMessageLiteral)
    {
        formattedExpression = string.Empty;
        staticMessageLiteral = null;

        if (!IsNullOrDefaultExpression(expr, semanticModel, ct, out var isNullLiteral))
        {
            return false;
        }

        if (isNullLiteral)
        {
            if (exprIsNullableValueType || targetIsNullableValueType)
            {
                var nullableFqn = $"global::System.Nullable<{nonNullableTargetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}>";
                formattedExpression = $"default({nullableFqn})";
                exprIsNullableValueType = true;
            }
            else
            {
                formattedExpression = "null";
            }

            staticMessageLiteral = string.Empty;
            return true;
        }

        if (effectiveType is null)
        {
            return false;
        }

        formattedExpression = $"default({effectiveType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})";
        if (effectiveType.IsReferenceType || exprIsNullableValueType)
        {
            staticMessageLiteral = string.Empty;
        }

        return true;
    }

    private static bool TryParseComparer(
        ExpressionSyntax comparerExpr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string? formattedComparer,
        out string? comparerTypeFqn,
        out bool requiresStaticField)
    {
        formattedComparer = null;
        comparerTypeFqn = null;
        requiresStaticField = false;

        // Literal null / default means "no custom comparer".
        if (IsNullOrDefaultExpression(comparerExpr, semanticModel, ct, out _))
        {
            return true;
        }

        var constant = semanticModel.GetConstantValue(comparerExpr, ct);
        if (constant.HasValue && constant.Value is null)
        {
            return true;
        }

        // Accessible static field/property (e.g., StringComparer.OrdinalIgnoreCase, EqualityComparer<string>.Default).
        if (TryParseAccessibleStaticMember(comparerExpr, semanticModel, ct, out var memberExpr, out var memberType))
        {
            formattedComparer = memberExpr;
            comparerTypeFqn = memberType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            requiresStaticField = false;
            return true;
        }

        // Accessible object creation with static arguments (e.g., new CustomComparer()), hoisted to a static field.
        if (TryParseStaticObjectCreation(comparerExpr, semanticModel, ct, out var creationExpr, out var createdType))
        {
            formattedComparer = creationExpr;
            comparerTypeFqn = createdType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            requiresStaticField = true;
            return true;
        }

        return false;
    }

    private static bool IsNullOrDefaultExpression(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out bool isNullLiteral)
    {
        isNullLiteral = false;
        var unwrapped = UnwrapParenthesesAndCasts(expr);

        if (unwrapped.IsKind(SyntaxKind.NullLiteralExpression))
        {
            isNullLiteral = true;
            return true;
        }

        if (unwrapped.IsKind(SyntaxKind.DefaultLiteralExpression) || unwrapped is DefaultExpressionSyntax)
        {
            var type = semanticModel.GetTypeInfo(expr, ct).ConvertedType ?? semanticModel.GetTypeInfo(expr, ct).Type;
            isNullLiteral = type is not null && (type.IsReferenceType || TryUnwrapNullableValueType(type, out _));
            return true;
        }

        return false;
    }

    private static ExpressionSyntax UnwrapParenthesesAndCasts(ExpressionSyntax expr)
    {
        var current = expr;
        while (true)
        {
            if (current is ParenthesizedExpressionSyntax paren)
            {
                current = paren.Expression;
            }
            else if (current is CastExpressionSyntax cast)
            {
                current = cast.Expression;
            }
            else
            {
                return current;
            }
        }
    }

    private static bool TryParseAccessibleStaticMember(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string formattedExpression,
        out ITypeSymbol? memberType)
    {
        formattedExpression = string.Empty;
        memberType = null;

        var symbol = semanticModel.GetSymbolInfo(expr, ct).Symbol;
        if (symbol is IFieldSymbol { IsStatic: true } fieldSym &&
            IsAccessibleFromCompilation(fieldSym, semanticModel.Compilation) &&
            fieldSym.ContainingType is not null)
        {
            var containingFqn = fieldSym.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            formattedExpression = $"{containingFqn}.{fieldSym.Name}";
            memberType = fieldSym.Type;
            return true;
        }

        if (symbol is IPropertySymbol { IsStatic: true, GetMethod: not null } propSym &&
            IsAccessibleFromCompilation(propSym.GetMethod, semanticModel.Compilation) &&
            propSym.ContainingType is not null)
        {
            var containingFqn = propSym.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            formattedExpression = $"{containingFqn}.{propSym.Name}";
            memberType = propSym.Type;
            return true;
        }

        return false;
    }

    private static bool TryParseStaticObjectCreation(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string formattedExpression,
        out ITypeSymbol? createdType)
    {
        formattedExpression = string.Empty;
        createdType = null;

        if (expr is not BaseObjectCreationExpressionSyntax { Initializer: null } creation)
        {
            return false;
        }

        if (semanticModel.GetSymbolInfo(creation, ct).Symbol is not IMethodSymbol ctor ||
            !IsAccessibleFromCompilation(ctor, semanticModel.Compilation) ||
            ctor.ContainingType is null)
        {
            return false;
        }

        var args = creation.ArgumentList?.Arguments ?? default;
        var formattedArgs = new List<string>(args.Count);
        for (var i = 0; i < args.Count; i++)
        {
            var argExpr = args[i].Expression;
            var argType = i < ctor.Parameters.Length
                ? ctor.Parameters[i].Type
                : semanticModel.GetTypeInfo(argExpr, ct).Type;
            if (argType is null)
            {
                return false;
            }

            var argIsNullable = TryUnwrapNullableValueType(argType, out var nonNullableArgType);
            if (!TryParseStaticExpression(
                    argExpr,
                    nonNullableArgType,
                    argIsNullable,
                    semanticModel,
                    ct,
                    out var formattedArg,
                    out _,
                    out _))
            {
                return false;
            }

            formattedArgs.Add(formattedArg);
        }

        createdType = ctor.ContainingType;
        var typeFqn = createdType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        formattedExpression = $"new {typeFqn}({string.Join(", ", formattedArgs)})";
        return true;
    }

    private static bool TryFormatConstant(
        object value,
        ITypeSymbol nonNullableTargetType,
        out string formattedExpression,
        out string? staticMessageLiteral)
    {
        staticMessageLiteral = null;

        if (nonNullableTargetType.TypeKind == TypeKind.Enum)
        {
            var enumFqn = nonNullableTargetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var underlying = FormatNumericOrPrimitive(value);
            if (underlying is null)
            {
                formattedExpression = string.Empty;
                return false;
            }

            formattedExpression = $"(({enumFqn}){underlying})";
            return true;
        }

        if (value is string strVal)
        {
            formattedExpression = SymbolDisplay.FormatLiteral(strVal, quote: true);
            staticMessageLiteral = strVal;
            return true;
        }

        if (value is char charVal)
        {
            formattedExpression = SymbolDisplay.FormatLiteral(charVal, quote: true);
            staticMessageLiteral = charVal.ToString();
            return true;
        }

        if (value is bool boolVal)
        {
            formattedExpression = boolVal ? "true" : "false";
            staticMessageLiteral = boolVal ? bool.TrueString : bool.FalseString;
            return true;
        }

        // Convert constant to match the target primitive type when implicit constant conversion applies (e.g. int 5 -> byte or decimal).
        var formatted = FormatForTargetSpecialType(value, nonNullableTargetType.SpecialType);
        if (formatted is null)
        {
            formattedExpression = string.Empty;
            return false;
        }

        formattedExpression = formatted;
        return true;
    }

    private static string? FormatForTargetSpecialType(object value, SpecialType targetSpecialType)
    {
        return targetSpecialType switch
        {
            SpecialType.System_SByte when TryToLong(value, out var v) => $"(sbyte){v.ToString(CultureInfo.InvariantCulture)}",
            SpecialType.System_Byte when TryToULong(value, out var v) => $"(byte){v.ToString(CultureInfo.InvariantCulture)}",
            SpecialType.System_Int16 when TryToLong(value, out var v) => $"(short){v.ToString(CultureInfo.InvariantCulture)}",
            SpecialType.System_UInt16 when TryToULong(value, out var v) => $"(ushort){v.ToString(CultureInfo.InvariantCulture)}",
            SpecialType.System_Int32 when value is int i => i == int.MinValue ? "int.MinValue" : i.ToString(CultureInfo.InvariantCulture),
            SpecialType.System_UInt32 when TryToULong(value, out var v) => $"{v.ToString(CultureInfo.InvariantCulture)}u",
            SpecialType.System_Int64 when TryToLong(value, out var v) => v == long.MinValue ? "long.MinValue" : $"{v.ToString(CultureInfo.InvariantCulture)}L",
            SpecialType.System_UInt64 when TryToULong(value, out var v) => $"{v.ToString(CultureInfo.InvariantCulture)}UL",
            SpecialType.System_Decimal => $"{Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)}m",
            SpecialType.System_Single => FormatFloat(Convert.ToSingle(value, CultureInfo.InvariantCulture)),
            SpecialType.System_Double => FormatDouble(Convert.ToDouble(value, CultureInfo.InvariantCulture)),
            _ => FormatNumericOrPrimitive(value),
        };
    }

    private static string? FormatNumericOrPrimitive(object value)
    {
        return value switch
        {
            sbyte v => $"(sbyte){v.ToString(CultureInfo.InvariantCulture)}",
            byte v => $"(byte){v.ToString(CultureInfo.InvariantCulture)}",
            short v => $"(short){v.ToString(CultureInfo.InvariantCulture)}",
            ushort v => $"(ushort){v.ToString(CultureInfo.InvariantCulture)}",
            int v => v == int.MinValue ? "int.MinValue" : v.ToString(CultureInfo.InvariantCulture),
            uint v => $"{v.ToString(CultureInfo.InvariantCulture)}u",
            long v => v == long.MinValue ? "long.MinValue" : $"{v.ToString(CultureInfo.InvariantCulture)}L",
            ulong v => $"{v.ToString(CultureInfo.InvariantCulture)}UL",
            float v => FormatFloat(v),
            double v => FormatDouble(v),
            decimal v => $"{v.ToString(CultureInfo.InvariantCulture)}m",
            char v => SymbolDisplay.FormatLiteral(v, quote: true),
            bool v => v ? "true" : "false",
            _ => null,
        };
    }

    private static string FormatFloat(float value)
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

        return $"{value.ToString("R", CultureInfo.InvariantCulture)}f";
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

        return $"{value.ToString("R", CultureInfo.InvariantCulture)}d";
    }

    private static bool TryToLong(object value, out long result)
    {
        switch (value)
        {
            case sbyte v:
                result = v;
                return true;
            case byte v:
                result = v;
                return true;
            case short v:
                result = v;
                return true;
            case ushort v:
                result = v;
                return true;
            case int v:
                result = v;
                return true;
            case uint v:
                result = v;
                return true;
            case long v:
                result = v;
                return true;
            default:
                result = 0;
                return false;
        }
    }

    private static bool TryToULong(object value, out ulong result)
    {
        switch (value)
        {
            case byte v:
                result = v;
                return true;
            case ushort v:
                result = v;
                return true;
            case uint v:
                result = v;
                return true;
            case ulong v:
                result = v;
                return true;
            case sbyte v when v >= 0:
                result = (ulong)v;
                return true;
            case short v when v >= 0:
                result = (ulong)v;
                return true;
            case int v when v >= 0:
                result = (ulong)v;
                return true;
            case long v when v >= 0:
                result = (ulong)v;
                return true;
            default:
                result = 0;
                return false;
        }
    }

    private static ComparisonStrategy DetermineStrategy(
        RuleKind kind,
        ITypeSymbol nonNullablePropType,
        bool hasCustomComparer)
    {
        if (kind is RuleKind.Equal or RuleKind.NotEqual)
        {
            if (hasCustomComparer)
            {
                return ComparisonStrategy.GenericHelper;
            }

            if (nonNullablePropType.SpecialType == SpecialType.System_String)
            {
                return ComparisonStrategy.StringOrdinal;
            }

            if (IsDirectEqualityType(nonNullablePropType))
            {
                return ComparisonStrategy.DirectOperator;
            }

            return ComparisonStrategy.GenericHelper;
        }

        return IsDirectOrderType(nonNullablePropType)
            ? ComparisonStrategy.DirectOperator
            : ComparisonStrategy.GenericHelper;
    }

    private static bool IsDirectEqualityType(ITypeSymbol type)
    {
        // Floating-point types define equality operators in .NET 7+ generic math,
        // but NaN == NaN is false with '==' whereas FluentValidation's Equals(NaN, NaN) is true.
        if (type.SpecialType is SpecialType.System_Single or SpecialType.System_Double)
        {
            return false;
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return true;
        }

        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
            case SpecialType.System_Char:
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Decimal:
            case SpecialType.System_DateTime:
            case SpecialType.System_IntPtr:
            case SpecialType.System_UIntPtr:
                return true;
        }

        var display = type.ToDisplayString();
        if (display is "System.Guid" or "System.DateTimeOffset" or "System.TimeSpan" or "System.DateOnly" or "System.TimeOnly")
        {
            return true;
        }

        // Value types defining both operator == and operator != can use direct operators without boxing.
        if (type.IsValueType && HasEqualityOperators(type))
        {
            return true;
        }

        return false;
    }

    private static bool IsDirectOrderType(ITypeSymbol type)
    {
        switch (type.SpecialType)
        {
            case SpecialType.System_Char:
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Decimal:
            case SpecialType.System_DateTime:
            case SpecialType.System_IntPtr:
            case SpecialType.System_UIntPtr:
                return true;
        }

        var display = type.ToDisplayString();
        return display is "System.DateTimeOffset" or "System.TimeSpan" or "System.DateOnly" or "System.TimeOnly";
    }

    private static bool HasEqualityOperators(ITypeSymbol type)
    {
        var hasEq = false;
        var hasNeq = false;

        foreach (var member in type.GetMembers())
        {
            if (member is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator, Parameters.Length: 2, ReturnType.SpecialType: SpecialType.System_Boolean } op &&
                SymbolEqualityComparer.Default.Equals(op.Parameters[0].Type, type) &&
                SymbolEqualityComparer.Default.Equals(op.Parameters[1].Type, type))
            {
                if (string.Equals(op.Name, "op_Equality", StringComparison.Ordinal))
                {
                    hasEq = true;
                }
                else if (string.Equals(op.Name, "op_Inequality", StringComparison.Ordinal))
                {
                    hasNeq = true;
                }
            }
        }

        return hasEq && hasNeq;
    }

    private static bool TryUnwrapNullableValueType(ITypeSymbol type, out ITypeSymbol unwrapped)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullableType)
        {
            unwrapped = nullableType.TypeArguments[0];
            return true;
        }

        unwrapped = type;
        return false;
    }

    private static bool IsAccessibleFromCompilation(ISymbol symbol, Compilation compilation)
    {
        var current = symbol;
        while (current is not null and not INamespaceSymbol)
        {
            var sameAssembly = SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, compilation.Assembly);
            var accessible = current.DeclaredAccessibility switch
            {
                Accessibility.Public => true,
                Accessibility.Internal or Accessibility.ProtectedOrInternal => sameAssembly,
                _ => false,
            };

            if (!accessible)
            {
                return false;
            }

            current = current.ContainingType;
        }

        return true;
    }
}
