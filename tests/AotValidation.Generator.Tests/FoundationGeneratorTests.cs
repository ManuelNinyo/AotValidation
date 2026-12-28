using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class FoundationGeneratorTests
{
    [Fact]
    public void StaticCascadeStop_LowersDirectlyToEarlyBreakAndReturn()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person
            {
                public string? Surname { get; set; }
                public string? Forename { get; set; }
            }

            public sealed class StopValidator : AbstractValidator<Person>
            {
                public StopValidator()
                {
                    ClassLevelCascadeMode = CascadeMode.Stop;
                    RuleLevelCascadeMode = CascadeMode.Stop;
                    RuleFor(p => p.Surname).NotNull().Equal("Foo");
                    RuleFor(p => p.Forename).Cascade(CascadeMode.Continue).NotNull().Equal("Bar");
                }
            }

            public static class Runner
            {
                public static void Run()
                {
                    var v = new StopValidator();
                    _ = v.Validate(new Person());
                }
            }
            """;

        var (generated, diagnostics) = RunGenerator(source);

        Assert.Empty(diagnostics);
        Assert.Contains("break;", generated, StringComparison.Ordinal);
        Assert.Contains("if (errors is not null)", generated, StringComparison.Ordinal);
        Assert.Contains("return new global::AotValidation.Results.ValidationResult(errors);", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void DependentRulesAndOptions_CompileCleanlyWithLazyFormatting()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person
            {
                public int Age { get; set; }
                public string? Surname { get; set; }
                public string? Forename { get; set; }
            }

            public static class Logger
            {
                public static void Log(int age) { }
            }

            public sealed class RichValidator : AbstractValidator<Person>
            {
                public RichValidator()
                {
                    RuleFor(p => p.Surname)
                        .NotNull()
                        .WithMessage("Static literal")
                        .WithErrorCode("E001")
                        .WithSeverity(Severity.Warning)
                        .WithState(p => p.Age)
                        .OnFailure(p => Logger.Log(p.Age))
                        .NotEmpty()
                        .WithMessage("{PropertyName} was '{PropertyValue}'")
                        .WithName("Last Name")
                        .DependentRules(() =>
                        {
                            RuleFor(p => p.Forename).NotNull().OverridePropertyName("FirstName");
                        });
                }
            }

            public static class Runner
            {
                public static void Run()
                {
                    var v = new RichValidator();
                    _ = v.Validate(new Person());
                }
            }
            """;

        var (generated, diagnostics) = RunGenerator(source);

        Assert.Empty(diagnostics);
        Assert.Contains("\"Static literal\"", generated, StringComparison.Ordinal);
        Assert.Contains("ValidationHelpers.FormatMessage", generated, StringComparison.Ordinal);
        Assert.Contains("ErrorCode = \"E001\"", generated, StringComparison.Ordinal);
        Assert.Contains("Severity = global::AotValidation.Severity.Warning", generated, StringComparison.Ordinal);
        Assert.Contains("CustomState = (instance.Age)", generated, StringComparison.Ordinal);
        Assert.Contains("global::Demo.Logger.Log(instance.Age);", generated, StringComparison.Ordinal);
        Assert.Contains("__errorsBefore_", generated, StringComparison.Ordinal);
        Assert.Contains("\"FirstName\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void ClosureCaptureInOptionLambda_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Surname { get; set; } }

            public sealed class CapturingValidator : AbstractValidator<Person>
            {
                public CapturingValidator(string stateValue)
                {
                    RuleFor(p => p.Surname).NotNull().WithState(p => stateValue);
                }
            }
            """;

        var (_, diagnostics) = RunGenerator(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
    }

    [Fact]
    public void IncrementalPipeline_CachesUnchangedValidatorWithOptionsAndDependentRules()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person
            {
                public string? Surname { get; set; }
                public string? Forename { get; set; }
            }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator()
                {
                    ClassLevelCascadeMode = CascadeMode.Stop;
                    RuleFor(p => p.Surname)
                        .Cascade(CascadeMode.Stop)
                        .NotNull()
                        .WithMessage("{PropertyName} is required")
                        .WithSeverity(Severity.Warning)
                        .WithErrorCode("REQ")
                        .DependentRules(() =>
                        {
                            RuleFor(p => p.Forename).NotEmpty();
                        });
                }
            }

            public static class Runner
            {
                public static void Run()
                {
                    var v = new PersonValidator();
                    _ = v.Validate(new Person());
                }
            }
            """;

        var compilation = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        var options = new GeneratorDriverOptions(
            disabledOutputs: IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            driverOptions: options);

        driver = driver.RunGenerators(compilation);
        var secondCompilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Unrelated { public static class Marker { } }"));
        driver = driver.RunGenerators(secondCompilation);

        var runResult = driver.GetRunResult().Results[0];
        var validatorSteps = runResult.TrackedSteps["ExtractValidators"];
        Assert.All(
            validatorSteps.SelectMany(static s => s.Outputs),
            static o => Assert.True(o.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));
    }

    private static (string Generated, System.Collections.Immutable.ImmutableArray<Diagnostic> Diagnostics) RunGenerator(string source)
    {
        var compilation = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);
        var result = driver.GetRunResult();
        var generated = string.Concat(result.GeneratedTrees.Select(static t => t.GetText().ToString()));

        var compileErrors = outputCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error && !string.Equals(d.Id, "CS9137", StringComparison.Ordinal))
            .ToArray();
        Assert.Empty(compileErrors);

        return (generated, diagnostics);
    }
}
