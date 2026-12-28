using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class PredicateGeneratorTests
{
    [Fact]
    public void Must_InlineExpressionLambda_EmitsInlinedCheckWithNoClosures()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator()
                {
                    RuleFor(x => x.Forename).Must(forename => forename == "Jeremy");
                }
            }
            """;

        var (generated, diagnostics) = RunGenerator(source);

        Assert.Empty(diagnostics);
        Assert.Contains("if (!(__prop == \"Jeremy\"))", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("__pred_", generated, StringComparison.Ordinal);
        var checkSection = generated[generated.IndexOf("var __prop", StringComparison.Ordinal)..];
        Assert.DoesNotContain("=>", checkSection, StringComparison.Ordinal);
    }

    [Fact]
    public void Must_BlockBodyLambda_EmitsStaticHelperWithNoClosures()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator()
                {
                    RuleFor(x => x.Forename).Must(forename =>
                    {
                        if (forename is null)
                        {
                            return false;
                        }

                        return forename.Length > 2;
                    });
                }
            }
            """;

        var (generated, diagnostics) = RunGenerator(source);

        Assert.Empty(diagnostics);
        Assert.Contains("private static bool __pred_Demo_PersonValidator_0(", generated, StringComparison.Ordinal);
        Assert.Contains("if (!__pred_Demo_PersonValidator_0(__prop))", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Custom_StatelessLambda_EmitsStaticHelperAndPooledContext()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Surname { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator()
                {
                    RuleFor(x => x.Surname).Custom((surname, ctx) =>
                    {
                        if (surname is null)
                        {
                            ctx.AddFailure("Missing");
                        }
                    });
                }
            }
            """;

        var (generated, diagnostics) = RunGenerator(source);

        Assert.Empty(diagnostics);
        Assert.Contains("private static void __custom_Demo_PersonValidator_0(", generated, StringComparison.Ordinal);
        Assert.Contains("CustomValidationHelpers.RentContext", generated, StringComparison.Ordinal);
        Assert.Contains("CustomValidationHelpers.ReturnContext", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Must_CapturesLocalVariable_ReportsAotv003()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class CapturingValidator : AbstractValidator<Person>
            {
                public CapturingValidator()
                {
                    var expected = "Jeremy";
                    RuleFor(x => x.Forename).Must(forename => forename == expected);
                }
            }
            """;

        var (_, diagnostics) = RunGenerator(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV003", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("expected", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Must_CapturesConstructorParameter_ReportsAotv003()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class CapturingValidator : AbstractValidator<Person>
            {
                public CapturingValidator(string expected)
                {
                    RuleFor(x => x.Forename).Must(forename => forename == expected);
                }
            }
            """;

        var (_, diagnostics) = RunGenerator(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV003", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("expected", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Must_CapturesInstanceFieldOrMethod_ReportsAotv003()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class CapturingValidator : AbstractValidator<Person>
            {
                private readonly string _expected = "Jeremy";

                public CapturingValidator()
                {
                    RuleFor(x => x.Forename).Must(forename => forename == _expected);
                    RuleFor(x => x.Forename).Must(IsMatch);
                }

                private bool IsMatch(string? value) => value == _expected;
            }
            """;

        var (_, diagnostics) = RunGenerator(source);

        var aotv003 = diagnostics.Where(static d => string.Equals(d.Id, "AOTV003", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, aotv003.Count);
        Assert.Contains(aotv003, static d => d.GetMessage(CultureInfo.InvariantCulture).Contains("_expected", StringComparison.Ordinal));
        Assert.Contains(aotv003, static d => d.GetMessage(CultureInfo.InvariantCulture).Contains("IsMatch", StringComparison.Ordinal));
    }

    [Fact]
    public void Custom_CapturesDynamicState_ReportsAotv003()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class CapturingCustomValidator : AbstractValidator<Person>
            {
                public CapturingCustomValidator(string message)
                {
                    RuleFor(x => x.Forename).Custom((name, ctx) =>
                    {
                        if (string.IsNullOrEmpty(name))
                        {
                            ctx.AddFailure(message);
                        }
                    });
                }
            }
            """;

        var (_, diagnostics) = RunGenerator(source);

        var diag = Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV003", StringComparison.Ordinal));
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Contains("message", diag.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Must_InaccessiblePrivateStaticMethod_ReportsAotv001()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class PrivateMethodValidator : AbstractValidator<Person>
            {
                public PrivateMethodValidator()
                {
                    RuleFor(x => x.Forename).Must(IsValid);
                }

                private static bool IsValid(string? value) => value is not null;
            }
            """;

        var (generated, diagnostics) = RunGenerator(source);

        Assert.Single(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.DoesNotContain("IsValid(", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Must_Aotv003_SuppressedByPragma()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class SuppressedValidator : AbstractValidator<Person>
            {
                public SuppressedValidator(string expected)
                {
            #pragma warning disable AOTV003
                    RuleFor(x => x.Forename).Must(forename => forename == expected);
            #pragma warning restore AOTV003
                }
            }
            """;

        var (_, diagnostics) = RunGenerator(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void MustAndCustom_GeneratorPipelineIsIncremental()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person { public string? Forename { get; set; } }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator()
                {
                    RuleFor(x => x.Forename)
                        .Must(x => x == "Jeremy")
                        .Custom((name, ctx) =>
                        {
                            if (name is null)
                            {
                                ctx.AddFailure("Required");
                            }
                        });
                }
            }
            """;

        var compilation1 = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        var options = new GeneratorDriverOptions(
            disabledOutputs: IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true);

        GeneratorDriver driver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], driverOptions: options);
        driver = driver.RunGenerators(compilation1);

        var compilation2 = compilation1.AddSyntaxTrees(CSharpSyntaxTree.ParseText("// unrelated comment"));
        driver = driver.RunGenerators(compilation2);

        var runResult = driver.GetRunResult();
        var result = Assert.Single(runResult.Results);
        var validatorSteps = result.TrackedSteps["ExtractValidators"];
        Assert.All(validatorSteps, static step =>
            Assert.All(step.Outputs, static output =>
                Assert.True(output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)));
    }

    private static (string Generated, ImmutableArray<Diagnostic> Diagnostics) RunGenerator(string source)
    {
        var compilation = GeneratorTestHelper.CreateCompilation(source);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var result = driver.GetRunResult();
        var generated = string.Concat(result.GeneratedTrees.Select(static t => t.GetText().ToString()));
        return (generated, diagnostics);
    }
}
