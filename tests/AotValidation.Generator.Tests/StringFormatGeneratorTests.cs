using AotValidation.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class StringFormatGeneratorTests
{
    private const string ValidSource = """
        using System.Text.RegularExpressions;
        using AotValidation;

        namespace Demo;

        public sealed class Contact
        {
            public string? Email { get; set; }
            public string? LegacyEmail { get; set; }
            public string? CardNumber { get; set; }
            public string? Code { get; set; }
            public string? DynamicPattern { get; set; }
            public Regex? DynamicRegex { get; set; }
        }

        public sealed class ContactValidator : AbstractValidator<Contact>
        {
            public ContactValidator()
            {
                RuleFor(x => x.Email).EmailAddress();
                RuleFor(x => x.LegacyEmail).EmailAddress(EmailValidationMode.Net4xRegex);
                RuleFor(x => x.CardNumber).CreditCard();
                RuleFor(x => x.Code).Matches(@"^\w\d\z");
                RuleFor(x => x.Code).Matches(x => x.DynamicPattern);
                RuleFor(x => x.Code).Matches(x => x.DynamicRegex);
            }
        }

        public static class Runner
        {
            public static void Run()
            {
                var validator = new ContactValidator();
                _ = validator.Validate(new Contact());
            }
        }
        """;

    private const string UnsupportedSource = """
        using AotValidation;

        namespace Demo;

        public sealed class Contact
        {
            public string? Code { get; set; }
        }

        public sealed class BadValidator : AbstractValidator<Contact>
        {
            private readonly string _instancePattern = @"^\d+$";

            public BadValidator()
            {
                RuleFor(x => x.Code).Matches(_instancePattern);
            }
        }
        """;

    private static (CSharpCompilation Compilation, CSharpParseOptions ParseOptions) CreateCompilation(string source)
    {
        var parseOptions = CSharpParseOptions.Default.WithFeatures(
            [new KeyValuePair<string, string>("InterceptorsNamespaces", "AotValidation.Generated")]);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, options: parseOptions, path: "StringFormatTest.cs");
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(static a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        references.Add(MetadataReference.CreateFromFile(typeof(AbstractValidator<>).Assembly.Location));

        var compilation = CSharpCompilation.Create(
            assemblyName: "StringFormatGeneratorTestAssembly",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return (compilation, parseOptions);
    }

    [Fact]
    public void Generator_EmitsZeroAllocHelpersAndHoistedStaticRegex()
    {
        var (compilation, parseOptions) = CreateCompilation(ValidSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var diagnostics);
        var result = driver.GetRunResult();

        Assert.Empty(diagnostics);
        Assert.Single(result.GeneratedTrees);
        var text = result.GeneratedTrees[0].GetText().ToString();

        Assert.Contains("StringFormatValidationHelpers.FailsAspNetCoreEmail", text, StringComparison.Ordinal);
        Assert.Contains("StringFormatValidationHelpers.FailsNet4xEmail", text, StringComparison.Ordinal);
        Assert.Contains("StringFormatValidationHelpers.FailsCreditCard", text, StringComparison.Ordinal);
        Assert.Contains("private static readonly global::System.Text.RegularExpressions.Regex s_regex_", text, StringComparison.Ordinal);
        Assert.Contains("StringFormatValidationHelpers.FailsRegex", text, StringComparison.Ordinal);
        Assert.Contains("StringFormatValidationHelpers.FailsDynamicRegex", text, StringComparison.Ordinal);

        var errors = updatedCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Generator_ReportsAotv001ForDynamicInstancePattern()
    {
        var (compilation, parseOptions) = CreateCompilation(UnsupportedSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        var diag = Assert.Single(diagnostics);
        Assert.Equal("AOTV001", diag.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
    }

    [Fact]
    public void Generator_IsIncrementalAcrossRepeatedRuns()
    {
        var (compilation, parseOptions) = CreateCompilation(ValidSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation);
        var updatedCompilation = compilation.AddSyntaxTrees(
            CSharpSyntaxTree.ParseText("namespace Unrelated { public sealed class Dummy { } }", options: parseOptions, path: "Dummy.cs"));
        driver = driver.RunGenerators(updatedCompilation);

        var runResult = driver.GetRunResult().Results[0];
        var outputSteps = runResult.TrackedOutputSteps.SelectMany(static kvp => kvp.Value).SelectMany(static s => s.Outputs).ToList();
        Assert.NotEmpty(outputSteps);
        Assert.All(outputSteps, static o => Assert.True(o.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));
    }
}
