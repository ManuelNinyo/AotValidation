namespace AotValidation.Generator.Models;

internal enum InterceptedMethodKind
{
    Validate,
    ValidateAndThrow,
}

internal sealed record InterceptorSiteModel(
    string ValidatorFullyQualifiedName,
    string TargetTypeFullyQualifiedName,
    string DeclaringReceiverTypeFullyQualifiedName,
    bool IsBridge,
    InterceptedMethodKind MethodKind,
    int Version,
    string Data);

internal sealed record InterceptorSiteExtraction(
    InterceptorSiteModel? Site,
    DiagnosticInfo? Diagnostic);
