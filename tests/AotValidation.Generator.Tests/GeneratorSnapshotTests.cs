using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using VerifyTests;
using VerifyXunit;
using Xunit;

namespace AotValidation.Generator.Tests;

public sealed partial class GeneratorSnapshotTests
{
    [GeneratedRegex("""InterceptsLocationAttribute\((?<ver>\d+),\s*"[^"]+"\)""", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex InterceptsLocationRegex();

    [Fact]
    public Task Snapshot_CoreValidator_ValidateAndValidateAndThrow()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Person
            {
                public string? Name { get; set; }
                public string? Code { get; set; }
            }

            public sealed class PersonValidator : AbstractValidator<Person>
            {
                public PersonValidator()
                {
                    RuleFor(p => p.Name).NotNull().NotEmpty().MinimumLength(2).MaximumLength(50);
                    RuleFor(p => p.Code).NotEmpty();
                }
            }

            public static class Runner
            {
                public static void Run()
                {
                    var validator = new PersonValidator();
                    _ = validator.Validate(new Person { Name = "Ada", Code = "C1" });
                    validator.ValidateAndThrow(new Person { Name = "Ada", Code = "C1" });
                }
            }
            """;

        return VerifyGeneratedSource(source);
    }

    [Fact]
    public Task Snapshot_BridgeValidator_Validate()
    {
        const string source = """
            using AotValidation;

            namespace Demo;

            public sealed class Order
            {
                public string? Reference { get; set; }
            }

            public sealed class OrderBridgeValidator : FluentValidation.AbstractValidator<Order>
            {
                public OrderBridgeValidator()
                {
                    RuleFor(o => o.Reference).NotEmpty().MinimumLength(3);
                }
            }

            public static class Runner
            {
                public static void Run()
                {
                    var validator = new OrderBridgeValidator();
                    _ = validator.Validate(new Order { Reference = "ORD-1" });
                }
            }
            """;

        return VerifyGeneratedSource(source);
    }

    [Fact]
    public Task Snapshot_MultipleAndPartialValidators_DeterministicOrder()
    {
        const string sourceA = """
            using AotValidation;

            namespace Demo;

            public sealed class Item
            {
                public string? Name { get; set; }
                public string? Sku { get; set; }
            }

            public sealed partial class ZebraValidator : AbstractValidator<Item>
            {
                public ZebraValidator()
                {
                    RuleFor((Item i) => i.Name).NotNull();
                }
            }

            public sealed class AlphaValidator : AbstractValidator<Item>
            {
                private const int MinSku = 4;

                public AlphaValidator() => RuleFor(i => i.Sku).MinimumLength(MinSku);
            }
            """;

        const string sourceB = """
            namespace Demo;

            public sealed partial class ZebraValidator
            {
                public ZebraValidator(bool _)
                {
                    RuleFor(i => i.Sku).NotEmpty();
                }
            }

            public static class Runner
            {
                public static void Run()
                {
                    var z = new ZebraValidator();
                    var a = new AlphaValidator();
                    _ = z.Validate(new Item());
                    _ = a.Validate(new Item());
                }
            }
            """;

        var compilation = GeneratorTestHelper.CreateCompilation(("A.cs", sourceA), ("B.cs", sourceB));
        return VerifyCompilation(compilation);
    }

    private static Task VerifyGeneratedSource(string source)
    {
        var compilation = GeneratorTestHelper.CreateCompilation(source);
        return VerifyCompilation(compilation);
    }

    private static Task VerifyCompilation(CSharpCompilation compilation)
    {
        var generator = new AotValidationGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGenerators(compilation);

        var settings = new VerifySettings();
        settings.UseDirectory("Snapshots");
        settings.AddScrubber(static sb =>
        {
            var replaced = InterceptsLocationRegex().Replace(
                sb.ToString(),
                """InterceptsLocationAttribute(${ver}, "<intercept-data>")""");
            sb.Clear();
            sb.Append(replaced);
        });

        return Verifier.Verify(driver, settings);
    }
}
