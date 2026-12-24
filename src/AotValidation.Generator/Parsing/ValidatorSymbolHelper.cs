using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;

namespace AotValidation.Generator.Parsing;

internal static class ValidatorSymbolHelper
{
    private const string CoreAssemblyName = "AotValidation";
    private const string BridgeAssemblyName = "AotValidation.FluentValidation";

    private const string CoreAbstractValidatorDisplay = "AotValidation.AbstractValidator<T>";
    private const string BridgeAbstractValidatorDisplay = "FluentValidation.AbstractValidator<T>";

    private const string CoreGenericInterfaceDisplay = "AotValidation.IValidator<T>";
    private const string CoreNonGenericInterfaceDisplay = "AotValidation.IValidator";
    private const string BridgeGenericInterfaceDisplay = "FluentValidation.IValidator<T>";
    private const string BridgeNonGenericInterfaceDisplay = "FluentValidation.IValidator";

    public static bool TryGetValidatorBaseType(
        INamedTypeSymbol symbol,
        bool includeSelf,
        out ITypeSymbol? targetType,
        out bool isBridge)
    {
        var current = includeSelf ? symbol : symbol.BaseType;
        while (current is not null)
        {
            if (TryMatchAbstractValidator(current, out targetType, out isBridge))
            {
                return true;
            }

            current = current.BaseType;
        }

        targetType = null;
        isBridge = false;
        return false;
    }

    public static bool HasExplicitValidationOverride(
        INamedTypeSymbol concreteType,
        ITypeSymbol targetType,
        InterceptedMethodKind methodKind)
    {
        var current = concreteType;
        while (current is not null && !TryMatchAbstractValidator(current, out _, out _))
        {
            var hasMatchingOverride = current
                .GetMembers()
                .OfType<IMethodSymbol>()
                .Any(method =>
                    !method.IsStatic &&
                    method.Parameters.Length == 1 &&
                    SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, targetType) &&
                    (string.Equals(method.Name, "Validate", StringComparison.Ordinal) ||
                     (methodKind == InterceptedMethodKind.ValidateAndThrow &&
                      string.Equals(method.Name, "ValidateAndThrow", StringComparison.Ordinal))));

            if (hasMatchingOverride)
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static bool TryMatchAbstractValidator(
        INamedTypeSymbol type,
        out ITypeSymbol? targetType,
        out bool isBridge)
    {
        if (type.IsGenericType)
        {
            var asmName = type.OriginalDefinition.ContainingAssembly?.Name;
            var orig = type.OriginalDefinition.ToDisplayString();

            if (string.Equals(asmName, CoreAssemblyName, StringComparison.Ordinal) &&
                string.Equals(orig, CoreAbstractValidatorDisplay, StringComparison.Ordinal))
            {
                targetType = type.TypeArguments[0];
                isBridge = false;
                return true;
            }

            if (string.Equals(asmName, BridgeAssemblyName, StringComparison.Ordinal) &&
                string.Equals(orig, BridgeAbstractValidatorDisplay, StringComparison.Ordinal))
            {
                targetType = type.TypeArguments[0];
                isBridge = true;
                return true;
            }
        }

        targetType = null;
        isBridge = false;
        return false;
    }

    public static bool IsValidatorInterface(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || named.TypeKind != TypeKind.Interface)
        {
            return false;
        }

        if (IsDirectValidatorInterface(named))
        {
            return true;
        }

        return named.AllInterfaces.Any(IsDirectValidatorInterface);
    }

    public static bool IsValidatorTypeParameter(ITypeParameterSymbol typeParameter)
    {
        foreach (var constraint in typeParameter.ConstraintTypes)
        {
            if (IsValidatorInterface(constraint))
            {
                return true;
            }

            if (constraint is INamedTypeSymbol named &&
                TryGetValidatorBaseType(named, includeSelf: true, out _, out _))
            {
                return true;
            }

            if (constraint is ITypeParameterSymbol nested && IsValidatorTypeParameter(nested))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsNonConcreteValidatorReceiver(ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Dynamic)
        {
            return true;
        }

        if (type is ITypeParameterSymbol typeParameter)
        {
            return IsValidatorTypeParameter(typeParameter);
        }

        if (type is not INamedTypeSymbol named)
        {
            return false;
        }

        if (IsValidatorInterface(named))
        {
            return true;
        }

        if (!TryGetValidatorBaseType(named, includeSelf: true, out _, out _))
        {
            return false;
        }

        return named.IsAbstract || named.IsGenericType || named.DeclaringSyntaxReferences.IsDefaultOrEmpty;
    }

    public static string MakeSafeIdentifier(string name)
    {
        var sb = new StringBuilder(name.Length + 1);
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (i == 0 && char.IsDigit(ch))
            {
                sb.Append('_');
            }

            sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }

        return sb.ToString();
    }

    private static bool IsDirectValidatorInterface(INamedTypeSymbol iface)
    {
        var asmName = iface.OriginalDefinition.ContainingAssembly?.Name;
        var orig = iface.OriginalDefinition.ToDisplayString();

        if (string.Equals(asmName, CoreAssemblyName, StringComparison.Ordinal))
        {
            return string.Equals(orig, CoreGenericInterfaceDisplay, StringComparison.Ordinal) ||
                string.Equals(orig, CoreNonGenericInterfaceDisplay, StringComparison.Ordinal);
        }

        if (string.Equals(asmName, BridgeAssemblyName, StringComparison.Ordinal))
        {
            return string.Equals(orig, BridgeGenericInterfaceDisplay, StringComparison.Ordinal) ||
                string.Equals(orig, BridgeNonGenericInterfaceDisplay, StringComparison.Ordinal);
        }

        return false;
    }
}
