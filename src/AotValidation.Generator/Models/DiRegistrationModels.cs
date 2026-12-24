using Microsoft.CodeAnalysis.Text;

namespace AotValidation.Generator.Models;

internal enum DiRegistrationMethodKind
{
    FromAssemblyContainingGeneric,
    FromAssemblyContainingType,
    FromAssembly,
    FromAssemblies,
}

internal enum IncludeInternalTypesMode
{
    False,
    True,
    Runtime,
}

internal sealed record DiValidatorDescriptor(
    string ValidatorFullyQualifiedName,
    string SafeIdentifier,
    string InterfaceFullyQualifiedName,
    string TargetTypeFullyQualifiedName,
    string? NonGenericInterfaceFullyQualifiedName,
    bool IsPublic,
    bool IsBridge,
    bool HasGeneratedValidateMethod);

internal sealed record DiDiagnosticInfo(
    string ExpressionText,
    string FilePath,
    TextSpan Span,
    LinePositionSpan LineSpan);

internal sealed record DiRegistrationSiteModel(
    DiRegistrationMethodKind MethodKind,
    int Version,
    string Data,
    IncludeInternalTypesMode IncludeInternalTypes,
    EquatableArray<DiValidatorDescriptor> Validators);

internal sealed record DiCallSiteResult(
    DiRegistrationSiteModel? Site,
    DiDiagnosticInfo? Diagnostic);
