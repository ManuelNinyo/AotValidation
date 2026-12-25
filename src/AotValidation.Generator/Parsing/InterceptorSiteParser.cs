using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

internal static class InterceptorSiteParser
{
    public static bool IsCandidateInvocation(SyntaxNode node)
    {
        if (node is not InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax memberAccess,
                ArgumentList.Arguments.Count: 1,
            })
        {
            return false;
        }

        var name = memberAccess.Name.Identifier.ValueText;
        return string.Equals(name, "Validate", StringComparison.Ordinal) ||
            string.Equals(name, "ValidateAndThrow", StringComparison.Ordinal);
    }

    public static bool IsCandidateDiRegistration(SyntaxNode node)
    {
        if (node is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax memberAccess })
        {
            return false;
        }

        var name = memberAccess.Name.Identifier.ValueText;
        return string.Equals(name, "AddValidatorsFromAssemblyContaining", StringComparison.Ordinal) ||
            string.Equals(name, "AddValidatorsFromAssembly", StringComparison.Ordinal) ||
            string.Equals(name, "AddValidatorsFromAssemblies", StringComparison.Ordinal);
    }

    public static InterceptorSiteExtraction? Transform(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
        {
            return null;
        }

        var receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression, ct).Type;
        if (receiverType is null)
        {
            return null;
        }

        if (ValidatorSymbolHelper.IsNonConcreteValidatorReceiver(receiverType))
        {
            return CreateNonInterceptableDiagnostic(invocation, receiverType, ct);
        }

        if (receiverType is not INamedTypeSymbol concreteType ||
            !ValidatorSymbolHelper.TryGetValidatorBaseType(concreteType, includeSelf: false, out var targetType, out var isBridge))
        {
            return null;
        }

        if (context.SemanticModel.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol methodSymbol)
        {
            return null;
        }

        var methodKind = string.Equals(memberAccess.Name.Identifier.ValueText, "ValidateAndThrow", StringComparison.Ordinal)
            ? InterceptedMethodKind.ValidateAndThrow
            : InterceptedMethodKind.Validate;

        if (ValidatorSymbolHelper.HasExplicitValidationOverride(concreteType, targetType!, methodKind))
        {
            return null;
        }

        return BuildInterceptorSite(invocation, concreteType, targetType!, isBridge, methodKind, methodSymbol, context.SemanticModel, ct);
    }

    private static InterceptorSiteExtraction? CreateNonInterceptableDiagnostic(
        InvocationExpressionSyntax invocation,
        ITypeSymbol receiverType,
        CancellationToken ct)
    {
        var kind = ValidatorSymbolHelper.IsValidatorInterface(receiverType)
            ? DiagnosticKind.NonInterceptableInterfaceCallSite
            : DiagnosticKind.NonInterceptableCallSite;
        var typeDisplay = receiverType.TypeKind == TypeKind.Dynamic
            ? "dynamic"
            : receiverType.ToDisplayString();

        var diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(kind, invocation, typeDisplay, ct);
        return diagnostic is null
            ? null
            : new InterceptorSiteExtraction(Site: null, Diagnostic: diagnostic);
    }

    private static InterceptorSiteExtraction? BuildInterceptorSite(
        InvocationExpressionSyntax invocation,
        INamedTypeSymbol concreteType,
        ITypeSymbol targetType,
        bool isBridge,
        InterceptedMethodKind methodKind,
        IMethodSymbol methodSymbol,
        SemanticModel semanticModel,
        CancellationToken ct)
    {
        if (!TryResolveReceiverType(methodSymbol, out var declaringReceiverType))
        {
            return CreateNonInterceptableDiagnostic(invocation, concreteType, ct);
        }

#pragma warning disable RSEXPERIMENTAL002
        var interceptableLocation = semanticModel.GetInterceptableLocation(invocation, ct);
#pragma warning restore RSEXPERIMENTAL002
        if (interceptableLocation is null)
        {
            return CreateNonInterceptableDiagnostic(invocation, concreteType, ct);
        }

        var site = new InterceptorSiteModel(
            ValidatorFullyQualifiedName: concreteType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            TargetTypeFullyQualifiedName: targetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            DeclaringReceiverTypeFullyQualifiedName: declaringReceiverType!,
            IsBridge: isBridge,
            MethodKind: methodKind,
            Version: interceptableLocation.Version,
            Data: interceptableLocation.Data);

        return new InterceptorSiteExtraction(site, Diagnostic: null);
    }

    private static bool TryResolveReceiverType(IMethodSymbol methodSymbol, out string? declaringReceiverType)
    {
        if (!methodSymbol.IsExtensionMethod)
        {
            declaringReceiverType = methodSymbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return true;
        }

        var reducedFrom = methodSymbol.ReducedFrom;
        if (reducedFrom is null || reducedFrom.IsGenericMethod)
        {
            declaringReceiverType = null;
            return false;
        }

        declaringReceiverType = reducedFrom.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return true;
    }
}
