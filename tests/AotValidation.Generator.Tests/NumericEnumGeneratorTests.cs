using AotValidation.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class NumericEnumGeneratorTests
{
    private const string ValidSource = """
        using System;
        using AotValidation;

        namespace Demo;

        public enum Status { Active = 1, Inactive = 2 }

        [Flags]
        public enum Permissions { Read = 1, Write = 2 }

        public sealed class Account
        {
            public decimal Balance { get; set; }
            public decimal? OptionalLimit { get; set; }
            public Status Status { get; set; }
            public Status? OptionalStatus { get; set; }
            public Permissions Perms { get; set; }
            public string? StatusName { get; set; }
            public string? StatusNameIgnoreCase { get; set; }
        }

        public sealed class AccountValidator : AbstractValidator<Account>
        {
            public AccountValidator()
            {
                RuleFor(x => x.Balance).PrecisionScale(6, 2, false);
                RuleFor(x => x.OptionalLimit).PrecisionScale(4, 2, true);
                RuleFor(x => x.Status).IsInEnum();
                RuleFor(x => x.OptionalStatus).IsInEnum();
                RuleFor(x => x.Perms).IsInEnum();
                RuleFor(x => x.StatusName).IsEnumName(typeof(Status), true);
                RuleFor(x => x.StatusNameIgnoreCase).IsEnumName(typeof(Status), false);
            }
        }

        public static class Runner
        {
            public static void Run()
            {
                var validator = new AccountValidator();
                _ = validator.Validate(new Account());
            }
        }
        """;

    private const string UnsupportedSource = """
        using System;
        using AotValidation;

        namespace Demo;

        public sealed class Account
        {
            public string? StatusName { get; set; }
            public int NotAnEnum { get; set; }
        }

        public sealed class BadEnumValidator : AbstractValidator<Account>
        {
            private readonly Type _dynamicType = typeof(DayOfWeek);

            public BadEnumValidator()
            {
                RuleFor(x => x.StatusName).IsEnumName(_dynamicType);
                RuleFor(x => x.NotAnEnum).IsInEnum();
            }
        }
        """;

    private static (CSharpCompilation Compilation, CSharpParseOptions ParseOptions) CreateCompilation(string source)
    {
        var parseOptions = CSharpParseOptions.Default.WithFeatures(
            [new KeyValuePair<string, string>("InterceptorsNamespaces", "AotValidation.Generated")]);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, options: parseOptions, path: "NumericEnumTest.cs");
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(static a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        references.Add(MetadataReference.CreateFromFile(typeof(AbstractValidator<>).Assembly.Location));

        var compilation = CSharpCompilation.Create(
            assemblyName: "NumericEnumGeneratorTestAssembly",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return (compilation, parseOptions);
    }

    [Fact]
    public void Generator_EmitsCompileTimeEnumTablesAndZeroReflectionChecks()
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

        Assert.Contains("NumericEnumValidationHelpers.FailsPrecisionScale", text, StringComparison.Ordinal);
        Assert.Contains("global::Demo.Status.Active or global::Demo.Status.Inactive", text, StringComparison.Ordinal);
        Assert.Contains("IsValidFlagsEnum_", text, StringComparison.Ordinal);
        Assert.Contains("\"Active\" or \"Inactive\"", text, StringComparison.Ordinal);
        Assert.Contains("global::System.StringComparison.OrdinalIgnoreCase", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Enum.IsDefined", text, StringComparison.Ordinal);

        var errors = updatedCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Generator_ReportsAotv001ForDynamicOrNonEnumRules()
    {
        var (compilation, parseOptions) = CreateCompilation(UnsupportedSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions);

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static d =>
        {
            Assert.Equal("AOTV001", d.Id);
            Assert.Equal(DiagnosticSeverity.Warning, d.Severity);
        });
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
