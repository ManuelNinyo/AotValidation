using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class GeneratorDiagnosticTests
{
    [Fact]
    public void UnsupportedRule_NonMemberLambda_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public sealed class BadValidator : AbstractValidator<Person>
            {
                public BadValidator()
                {
                    RuleFor(p => p.Name!.Trim()).NotEmpty();
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("RuleFor(p => p.Name!.Trim())", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void UnsupportedRule_NestedPropertyLambda_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Address { public string? City { get; set; } }
            public sealed class Person { public Address? Address { get; set; } }

            public sealed class BadValidator : AbstractValidator<Person>
            {
                public BadValidator()
                {
                    RuleFor(p => p.Address!.City).NotEmpty();
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal) && d.Severity == DiagnosticSeverity.Warning);
    }

    [Fact]
    public void UnsupportedRule_UnknownRuleMethod_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public static class CustomRules
            {
                public static IRuleBuilderOptions<T, TProp> UnsupportedRule<T, TProp>(this IRuleBuilder<T, TProp> b) => (IRuleBuilderOptions<T, TProp>)b;
            }

            public sealed class BadValidator : AbstractValidator<Person>
            {
                public BadValidator()
                {
                    RuleFor(p => p.Name).UnsupportedRule();
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("UnsupportedRule()", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void UnsupportedRule_NonConstantLengthArgument_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public sealed class BadValidator : AbstractValidator<Person>
            {
                public BadValidator(int minLength)
                {
                    RuleFor(p => p.Name).MinimumLength(minLength);
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("MinimumLength(minLength)", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void NonInterceptableCallSite_AbstractValidatorBaseType_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator() => RuleFor(p => p.Name).NotEmpty();
            }

            public static class Caller
            {
                public static void Invoke(AbstractValidator<Person> validator, Person person)
                {
                    _ = validator.Validate(person);
                    validator.ValidateAndThrow(person);
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var aotv001 = diagnostics.Where(static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, aotv001.Count);
        Assert.All(aotv001, static d => Assert.Equal(DiagnosticSeverity.Warning, d.Severity));
        Assert.Contains(aotv001, static d => d.GetMessage(CultureInfo.InvariantCulture).Contains("validator.Validate(person)", StringComparison.Ordinal));
        Assert.Contains(aotv001, static d => d.GetMessage(CultureInfo.InvariantCulture).Contains("validator.ValidateAndThrow(person)", StringComparison.Ordinal));
    }

    [Fact]
    public void NonInterceptableCallSite_IValidatorInterfaceWithoutDi_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator() => RuleFor(p => p.Name).NotEmpty();
            }

            public static class Caller
            {
                public static void Invoke(IValidator<Person> validator, Person person)
                {
                    _ = validator.Validate(person);
                    validator.ValidateAndThrow(person);
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var aotv001 = diagnostics.Where(static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, aotv001.Count);
        Assert.All(aotv001, static d => Assert.Equal(DiagnosticSeverity.Warning, d.Severity));
    }

    [Fact]
    public void NonInterceptableCallSite_GenericTypeParameterValidator_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public static class Caller
            {
                public static void Invoke<TValidator>(TValidator validator, Person person)
                    where TValidator : AbstractValidator<Person>
                {
                    _ = validator.Validate(person);
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
    }

    [Fact]
    public void NonInterceptableCallSite_DynamicReceiver_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public static class Caller
            {
                public static void Invoke(dynamic validator, Person person)
                {
                    _ = validator.Validate(person);
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("dynamic", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void DiRegisteredCompilation_IValidatorCallDoesNotEmitAotv001_ButAbstractBaseStillDoes()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public interface IServiceCollection { }

            public static class DiStub
            {
                public static IServiceCollection AddValidatorsFromAssemblyContaining<T>(this IServiceCollection services) => services;
            }

            public sealed class Person { public string? Name { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator() => RuleFor(p => p.Name).NotEmpty();
            }

            public static class Caller
            {
                public static void Setup(IServiceCollection services) => services.AddValidatorsFromAssemblyContaining<PersonValidator>();

                public static void InvokeInterface(IValidator<Person> validator, Person person)
                {
                    _ = validator.Validate(person);
                }

                public static void InvokeAbstract(AbstractValidator<Person> validator, Person person)
                {
                    _ = validator.Validate(person);
                }
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        var aotv001 = diagnostics.Where(static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal)).ToList();
        var single = Assert.Single(aotv001);
        Assert.Contains("AbstractValidator", single.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void UnrelatedValidateMethod_DoesNotEmitAotv001()
    {
        const string source = """
            namespace Demo;

            public sealed class CustomService
            {
                public bool Validate(string value) => !string.IsNullOrEmpty(value);
            }

            public static class Caller
            {
                public static bool Invoke(CustomService service) => service.Validate("ok");
            }
            """;

        var diagnostics = RunGeneratorAndGetDiagnostics(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void ExplicitValidateOverride_SkipsInterceptionAndDoesNotEmitAotv001()
    {
        const string source = """
            using AotValidation;
            using AotValidation.Results;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public sealed class OverridingValidator : AbstractValidator<Person>
            {
                public override ValidationResult Validate(Person instance) => ValidationResult.Valid;
            }

            public static class Caller
            {
                public static void Invoke(Person person)
                {
                    var validator = new OverridingValidator();
                    _ = validator.Validate(person);
                    validator.ValidateAndThrow(person);
                }
            }
            """;

        var compilation = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var result = driver.GetRunResult();

        Assert.Empty(diagnostics);
        var generated = string.Concat(result.GeneratedTrees.Select(static t => t.GetText().ToString()));
        Assert.DoesNotContain("Intercept_Demo_OverridingValidator", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Intercept_ValidateAndThrow_Demo_OverridingValidator", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void ExplicitValidateAndThrowOverride_SkipsValidateAndThrowInterceptionOnly()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Name { get; set; } }

            public sealed class CustomThrowValidator : AbstractValidator<Person>
            {
                public CustomThrowValidator() => RuleFor(p => p.Name).NotEmpty();

                public override void ValidateAndThrow(Person instance) => throw new System.InvalidOperationException("custom");
            }

            public static class Caller
            {
                public static void Invoke(Person person)
                {
                    var validator = new CustomThrowValidator();
                    _ = validator.Validate(person);
                    validator.ValidateAndThrow(person);
                }
            }
            """;

        var compilation = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var result = driver.GetRunResult();

        Assert.Empty(diagnostics);
        var generated = string.Concat(result.GeneratedTrees.Select(static t => t.GetText().ToString()));
        Assert.Contains("Intercept_Demo_CustomThrowValidator_0", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Intercept_ValidateAndThrow_Demo_CustomThrowValidator", generated, StringComparison.Ordinal);
    }

    private static ImmutableArray<Diagnostic> RunGeneratorAndGetDiagnostics(string source)
    {
        var compilation = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var runDiagnostics = driver.GetRunResult().Diagnostics;

        Assert.Equal(runDiagnostics.Length, diagnostics.Length);
        return diagnostics;
    }
}
