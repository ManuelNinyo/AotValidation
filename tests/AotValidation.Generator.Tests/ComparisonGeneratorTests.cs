using AotValidation.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class ComparisonGeneratorTests
{
    private const string ComparisonSource = """
        using System;
        using System.Collections.Generic;
        using AotValidation;

        namespace Demo;

        public sealed class CustomComparer : IEqualityComparer<string?>
        {
            public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
            public int GetHashCode(string? obj) => obj is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj);
        }

        public sealed class Order
        {
            public int MinQty { get; set; }
            public int MaxQty { get; set; }
            public int? OptionalQty { get; set; }
            public decimal Amount { get; set; }
            public double Ratio { get; set; }
            public string? Code { get; set; }
            public string? ConfirmCode { get; set; }
        }

        public sealed class OrderValidator : AbstractValidator<Order>
        {
            public OrderValidator()
            {
                RuleFor(x => x.Code).Equal("ABC");
                RuleFor(x => x.Code).NotEqual(x => x.ConfirmCode, StringComparer.OrdinalIgnoreCase);
                RuleFor(x => x.ConfirmCode).Equal("XYZ", new CustomComparer());
                RuleFor(x => x.MinQty).GreaterThan(0).LessThanOrEqualTo(x => x.MaxQty);
                RuleFor(x => x.MaxQty).GreaterThanOrEqualTo(x => x.OptionalQty);
                RuleFor(x => x.Amount).LessThan(100.5m);
                RuleFor(x => x.Ratio).GreaterThan(0.5);
            }
        }

        public static class Runner
        {
            public static void Run()
            {
                var validator = new OrderValidator();
                _ = validator.Validate(new Order());
            }
        }
        """;

    private const string UnsupportedOperandSource = """
        using AotValidation;

        namespace Demo;

        public sealed class Order
        {
            public int Qty { get; set; }
            public string? Code { get; set; }
        }

        public sealed class BadComparisonValidator : AbstractValidator<Order>
        {
            private int _instanceLimit = 5;

            public BadComparisonValidator()
            {
                RuleFor(x => x.Qty).GreaterThan(_instanceLimit);
                RuleFor(x => x.Code).Equal(x => x.Code!.Trim());
            }
        }
        """;

    private static (CSharpCompilation Compilation, CSharpParseOptions ParseOptions) CreateCompilation(string source)
    {
        var parseOptions = CSharpParseOptions.Default.WithFeatures(
            [new KeyValuePair<string, string>("InterceptorsNamespaces", "AotValidation.Generated")]);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, options: parseOptions, path: "ComparisonTest.cs");
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(static a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        references.Add(MetadataReference.CreateFromFile(typeof(AbstractValidator<>).Assembly.Location));

        var compilation = CSharpCompilation.Create(
            assemblyName: "ComparisonGeneratorTestAssembly",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return (compilation, parseOptions);
    }

    [Fact]
    public void Generator_EmitsDirectOperatorsOrdinalStringsAndZeroBoxingHelpers()
    {
        var (compilation, parseOptions) = CreateCompilation(ComparisonSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var diagnostics);
        var result = driver.GetRunResult();

        Assert.Empty(diagnostics);
        Assert.Single(result.GeneratedTrees);
        var text = result.GeneratedTrees[0].GetText().ToString();

        Assert.Contains("string.Equals(__prop, \"ABC\", global::System.StringComparison.Ordinal)", text, StringComparison.Ordinal);
        Assert.Contains("ComparisonValidationHelpers.AreEqual(__prop, __cmp, global::System.StringComparer.OrdinalIgnoreCase)", text, StringComparison.Ordinal);
        Assert.Contains("private static readonly global::Demo.CustomComparer s_comparer_Demo_OrderValidator_", text, StringComparison.Ordinal);
        Assert.Contains("if (__prop <= 0)", text, StringComparison.Ordinal);
        Assert.Contains("if (__prop > __cmp)", text, StringComparison.Ordinal);
        Assert.Contains("if (!__cmp.HasValue || __prop < __cmp.GetValueOrDefault())", text, StringComparison.Ordinal);
        Assert.Contains("if (__prop >= 100.5m)", text, StringComparison.Ordinal);
        Assert.Contains("ComparisonValidationHelpers.FailsGreaterThan<double>(__prop, 0.5d)", text, StringComparison.Ordinal);

        var compileErrors = updatedCompilation.GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToList();
        Assert.Empty(compileErrors);
    }

    [Fact]
    public void Generator_ComparisonRules_SecondPassIsCached()
    {
        var (compilation, parseOptions) = CreateCompilation(ComparisonSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation);
        driver = driver.RunGenerators(compilation);

        var runResult = driver.GetRunResult().Results[0];
        var trackedSteps = runResult.TrackedOutputSteps
            .SelectMany(static kvp => kvp.Value)
            .SelectMany(static step => step.Outputs)
            .ToList();

        Assert.NotEmpty(trackedSteps);
        Assert.All(
            trackedSteps,
            static output => Assert.True(
                output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                $"Expected Cached or Unchanged, got {output.Reason}"));
    }

    [Fact]
    public void Generator_UnsupportedComparisonOperands_ReportsAotv001()
    {
        var (compilation, parseOptions) = CreateCompilation(UnsupportedOperandSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var result = driver.GetRunResult();

        var aotv001 = result.Diagnostics.Where(static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, aotv001.Count);
        Assert.All(aotv001, static d => Assert.Equal(DiagnosticSeverity.Warning, d.Severity));
        Assert.Equal(2, diagnostics.Count(static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal)));
    }
}
