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
        description: "AotValidation intercepts concrete AbstractValidator<T> calls using statically known property expressions and supported rule methods with compile-time constant arguments.");

    public static readonly DiagnosticDescriptor NonInterceptableCallSite = new(
        id: "AOTV001",
        title: "Non-interceptable validation call site",
        messageFormat: "Validation call '{0}' cannot be statically intercepted by AotValidation.Generator because '{1}' is not a concrete source-defined AbstractValidator<T>",
        category: "AotValidation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "AotValidation requires a concrete, source-defined AbstractValidator<T> receiver type at the call site to emit a static C# Interceptor.");

    public static readonly DiagnosticDescriptor DynamicDiRegistration = new(
        id: "AOTV002",
        title: "Dynamic Dependency Injection validator registration cannot be statically resolved",
        messageFormat: "Dependency Injection registration '{0}' cannot be statically resolved at compile time and may fail at runtime under Native AOT",
        category: "AotValidation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "AotValidation intercepts ServiceCollectionExtensions.AddValidatorsFrom* calls using statically known assemblies or marker types (such as AddValidatorsFromAssemblyContaining<T>(), typeof(T), typeof(T).Assembly, or Assembly.GetExecutingAssembly()).");

    public static readonly DiagnosticDescriptor PredicateCapturesDynamicState = new(
        id: "AOTV003",
        title: "Predicate or custom rule captures dynamic runtime state",
        messageFormat: "Validation rule '{0}' captures runtime state '{1}' which cannot be statically lowered by AotValidation.Generator",
        category: "AotValidation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Must and Custom rules must use stateless/static lambdas or accessible static method groups without capturing instance state ('this'), constructor parameters, or outer local variables.");
}
