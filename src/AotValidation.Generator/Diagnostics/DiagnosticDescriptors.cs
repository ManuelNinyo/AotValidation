using Microsoft.CodeAnalysis;

namespace AotValidation.Generator.Diagnostics;

internal static class DiagnosticDescriptors
{
    public static readonly DiagnosticDescriptor UnsupportedExpression = new(
        id: "AOTV001",
        title: "Unsupported validation expression for static AOT interception",
        messageFormat: "Validation expression '{0}' cannot be statically lowered by AotValidation.Generator and may fail at runtime under Native AOT",
        category: "AotValidation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "AotValidation intercepts concrete AbstractValidator<T>.Validate calls using statically known property expressions and supported rule methods.");

    public static readonly DiagnosticDescriptor DynamicDiRegistration = new(
        id: "AOTV002",
        title: "Dynamic Dependency Injection validator registration cannot be statically resolved",
        messageFormat: "Dependency Injection registration '{0}' cannot be statically resolved at compile time and may fail at runtime under Native AOT",
        category: "AotValidation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "AotValidation intercepts ServiceCollectionExtensions.AddValidatorsFrom* calls using statically known assemblies or marker types (such as AddValidatorsFromAssemblyContaining<T>(), typeof(T), typeof(T).Assembly, or Assembly.GetExecutingAssembly()).");
}
