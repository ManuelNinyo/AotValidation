using AotValidation.Generator.Emission;
using AotValidation.Generator.Parsing;
using Microsoft.CodeAnalysis;

namespace AotValidation.Generator;

/// <summary>
/// Incremental Roslyn source generator that lowers AbstractValidator&lt;T&gt; rules
/// into zero-reflection static validation methods and C# Interceptors.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class AotValidationGenerator : IIncrementalGenerator
{
    /// <summary>
    /// Tracking name for the validator model extraction pipeline stage.
    /// </summary>
    internal const string ValidatorsStepName = "ExtractValidators";

    /// <summary>
    /// Tracking name for the interceptor site extraction pipeline stage.
    /// </summary>
    internal const string InterceptorSitesStepName = "ExtractInterceptorSites";

    /// <summary>
    /// Tracking name for the DI registration detection pipeline stage.
    /// </summary>
    internal const string DiRegistrationDetectionStepName = "DetectDiRegistrations";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var validatorsProvider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => ValidatorParser.IsCandidateClass(node),
                transform: static (ctx, ct) => ValidatorParser.Transform(ctx, ct))
            .Where(static m => m is not null)
            .WithTrackingName(ValidatorsStepName)!;

        var sitesProvider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => InterceptorSiteParser.IsCandidateInvocation(node),
                transform: static (ctx, ct) => InterceptorSiteParser.Transform(ctx, ct))
            .Where(static m => m is not null)
            .WithTrackingName(InterceptorSitesStepName)!;

        var hasDiRegistrationsProvider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => InterceptorSiteParser.IsCandidateDiRegistration(node),
                transform: static (_, _) => true)
            .Collect()
            .Select(static (matches, _) => !matches.IsDefaultOrEmpty)
            .WithTrackingName(DiRegistrationDetectionStepName);

        var combined = validatorsProvider
            .Collect()
            .Combine(sitesProvider.Collect())
            .Combine(hasDiRegistrationsProvider);

        context.RegisterSourceOutput(
            combined,
            static (spc, state) => InterceptorEmitter.Emit(spc, state.Left.Left!, state.Left.Right!, state.Right));
    }
}
