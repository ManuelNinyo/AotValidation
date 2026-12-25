using AotValidation.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed class NullRangeRuleGeneratorTests
{
    private const string ComprehensiveRulesSource = """
        using System;
        using System.Collections.Generic;
        using AotValidation;

        namespace Demo;

        public sealed class Item
        {
            public string? FirstName { get; set; }
            public string? ProductID { get; set; }
            public string? MyTVRemote { get; set; }
            public DateTime DateOfBirth { get; set; }
            public int Age { get; set; }
            public int? OptionalScore { get; set; }
            public decimal Price { get; set; }
            public List<string>? Tags { get; set; }
            public int MinLen { get; set; }
            public int MaxLen { get; set; }
        }

        public sealed class ItemComparer : IComparer<Item>
        {
            public int Compare(Item? x, Item? y) => 0;
        }

        public sealed class ItemValidator : AbstractValidator<Item>
        {
            public ItemValidator()
            {
                RuleFor(x => x.FirstName).NotNull().NotEmpty().Length(2, 20);
                RuleFor(x => x.ProductID).ExactLength(8);
                RuleFor(x => x.MyTVRemote).Null();
                RuleFor(x => x.DateOfBirth).NotEmpty().InclusiveBetween(new DateTime(2000, 1, 1), new DateTime(2030, 1, 1));
                RuleFor(x => x.Age).InclusiveBetween(1, 120);
                RuleFor(x => x.OptionalScore).ExclusiveBetween(0, 100);
                RuleFor(x => x.Price).InclusiveBetween(0.5m, 999.99m);
                RuleFor(x => x.Tags).Empty();
                RuleFor(x => x.FirstName).Length(x => x.MinLen, x => x.MaxLen);
            }
        }

        public sealed class Wrapper
        {
            public Item? Inner { get; set; }
        }

        public sealed class WrapperValidator : AbstractValidator<Wrapper>
        {
            public WrapperValidator()
            {
                RuleFor(x => x.Inner).InclusiveBetween(new Item { Age = 1 }, new Item { Age = 10 }, new ItemComparer());
            }
        }
        """;

    private const string UnsupportedBetweenArgSource = """
        using AotValidation;

        namespace Demo;

        public sealed class Person
        {
            public int Age { get; set; }
        }

        public sealed class DynamicBoundValidator : AbstractValidator<Person>
        {
            public DynamicBoundValidator()
            {
                var dynamicMin = 5;
                RuleFor(x => x.Age).InclusiveBetween(dynamicMin, 10);
            }
        }
        """;

    private static CSharpCompilation CreateCompilation(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, path: "NullRangeTest.cs");
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(static a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        references.Add(MetadataReference.CreateFromFile(typeof(AbstractValidator<>).Assembly.Location));

        return CSharpCompilation.Create(
            assemblyName: "NullRangeGeneratorTestAssembly",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    [Fact]
    public void Generator_EmitsDirectPrimitiveComparisonsHoistedComparersAndPascalCaseNames()
    {
        var compilation = CreateCompilation(ComprehensiveRulesSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var result = driver.GetRunResult();

        Assert.Empty(diagnostics);
        Assert.Single(result.GeneratedTrees);
        var generated = result.GeneratedTrees[0].GetText().ToString();

        // Direct primitive comparisons (no IComparable boxing)
        Assert.Contains(">= 1 &&", generated, StringComparison.Ordinal);
        Assert.Contains("<= 120", generated, StringComparison.Ordinal);
        Assert.Contains(".GetValueOrDefault() > 0 &&", generated, StringComparison.Ordinal);
        Assert.Contains(">= 0.5M &&", generated, StringComparison.Ordinal);

        // Hoisted static fields for reference-type bounds and comparers (0 B per Validate call)
        Assert.Contains("private static readonly global::Demo.ItemComparer", generated, StringComparison.Ordinal);

        // FluentValidation SplitPascalCase formatting
        Assert.Contains("'First Name'", generated, StringComparison.Ordinal);
        Assert.Contains("'Product ID'", generated, StringComparison.Ordinal);
        Assert.Contains("'My TV Remote'", generated, StringComparison.Ordinal);
        Assert.Contains("'Date Of Birth'", generated, StringComparison.Ordinal);

        // Dynamic lambda length bounds
        Assert.Contains("instance.MinLen", generated, StringComparison.Ordinal);
        Assert.Contains("instance.MaxLen", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_WithAllNullAndRangeRules_CachesOnSecondPass()
    {
        var compilation = CreateCompilation(ComprehensiveRulesSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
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
    public void Generator_DynamicBetweenArgument_ReportsAotv001()
    {
        var compilation = CreateCompilation(UnsupportedBetweenArgSource);
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var result = driver.GetRunResult();

        Assert.Contains(result.Diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
        Assert.Contains(diagnostics, static d => string.Equals(d.Id, "AOTV001", StringComparison.Ordinal));
    }
}
