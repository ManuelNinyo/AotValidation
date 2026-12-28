#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Text.RegularExpressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class RegexPerson
{
    public string? Surname { get; set; }

    public string? Forename { get; set; }

    public string? Regex { get; set; }

    public Regex? AnotherRegex { get; set; }
}

internal static partial class GeneratedRegexPatterns
{
    [GeneratedRegex(@"^\w\d\z", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    internal static partial Regex StrictWordDigit();
}

internal sealed class StrictRegexValidator : AbstractValidator<RegexPerson>
{
    public StrictRegexValidator()
    {
        RuleFor(x => x.Surname).Matches(@"^\w\d\z");
    }
}

internal sealed class DollarAnchorRegexValidator : AbstractValidator<RegexPerson>
{
    public DollarAnchorRegexValidator()
    {
        RuleFor(x => x.Surname).Matches(@"^\w\d$");
    }
}

internal sealed class LambdaStringRegexValidator : AbstractValidator<RegexPerson>
{
    public LambdaStringRegexValidator()
    {
        RuleFor(x => x.Surname).Matches(x => x.Regex);
    }
}

internal sealed class LambdaRegexObjectValidator : AbstractValidator<RegexPerson>
{
    public LambdaRegexObjectValidator()
    {
        RuleFor(x => x.Surname).Matches(x => x.AnotherRegex);
    }
}

internal sealed class RegexObjectValidator : AbstractValidator<RegexPerson>
{
    public RegexObjectValidator()
    {
#pragma warning disable MA0009 // Intentionally testing 1-arg Regex constructor parity.
        RuleFor(x => x.Surname).Matches(new Regex(@"^\w\d$"));
#pragma warning restore MA0009
    }
}

internal sealed class LazyConstantRegexValidator : AbstractValidator<RegexPerson>
{
    public LazyConstantRegexValidator()
    {
        RuleFor(x => x.Surname).Matches(x => @"^\w\d$");
    }
}

internal sealed class RegexOptionsValidator : AbstractValidator<RegexPerson>
{
    public RegexOptionsValidator()
    {
        RuleFor(x => x.Surname).Matches(@"^\w\d$", RegexOptions.Compiled);
    }
}

internal sealed class CaseInsensitiveRegexValidator : AbstractValidator<RegexPerson>
{
    public CaseInsensitiveRegexValidator()
    {
        RuleFor(x => x.Surname).Matches(@"^abc$", RegexOptions.IgnoreCase);
    }
}

internal sealed class GeneratedRegexMethodValidator : AbstractValidator<RegexPerson>
{
    public GeneratedRegexMethodValidator()
    {
        RuleFor(x => x.Surname).Matches(GeneratedRegexPatterns.StrictWordDigit());
    }
}

public sealed class RegularExpressionValidatorTests
{
    private readonly StrictRegexValidator _validator = new();
    private readonly LambdaStringRegexValidator _validator2 = new();
    private readonly LambdaRegexObjectValidator _validator3 = new();

    [Fact]
    public void When_the_text_matches_the_regular_expression_then_the_validator_should_pass()
    {
        var result = _validator.Validate(new RegexPerson { Surname = "S3" });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void When_the_text_does_not_match_the_regular_expression_then_the_validator_should_fail()
    {
        Assert.False(_validator.Validate(new RegexPerson { Surname = "S33" }).IsValid);
        Assert.False(_validator.Validate(new RegexPerson { Surname = " 5" }).IsValid);
    }

    [Fact]
    public void When_the_text_has_a_trailing_newline_the_strict_anchor_correctly_fails()
    {
        var result = _validator.Validate(new RegexPerson { Surname = "S3\n" });
        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_using_dollar_anchor_a_trailing_newline_is_still_considered_a_match()
    {
        var validator = new DollarAnchorRegexValidator();
        var result = validator.Validate(new RegexPerson { Surname = "S3\n" });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void When_the_text_is_empty_then_the_validator_should_fail()
    {
        var result = _validator.Validate(new RegexPerson { Surname = string.Empty });
        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_the_text_is_null_then_the_validator_should_pass()
    {
        var result = _validator.Validate(new RegexPerson { Surname = null });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void When_validation_fails_the_default_error_should_be_set()
    {
        var result = _validator.Validate(new RegexPerson { Surname = "S33" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("'Surname' is not in the correct format.", error.ErrorMessage);
        Assert.Equal("RegularExpressionValidator", error.ErrorCode);
    }

    [Fact]
    public void When_the_text_matches_the_lambda_regular_expression_then_the_validator_should_pass()
    {
        var result = _validator2.Validate(new RegexPerson { Surname = "S3", Regex = @"^\w\d$" });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void When_the_text_matches_the_lambda_regex_regular_expression_then_the_validator_should_pass()
    {
        var result = _validator3.Validate(new RegexPerson
        {
            Surname = "S3",
            AnotherRegex = new Regex(@"^\w\d$", RegexOptions.None, TimeSpan.FromSeconds(2)),
        });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void When_the_text_does_not_match_the_lambda_regular_expression_then_the_validator_should_fail()
    {
        Assert.False(_validator2.Validate(new RegexPerson { Surname = "S33", Regex = @"^\w\d$" }).IsValid);
        Assert.False(_validator2.Validate(new RegexPerson { Surname = " 5", Regex = @"^\w\d$" }).IsValid);
    }

    [Fact]
    public void When_the_text_does_not_match_the_lambda_regex_regular_expression_then_the_validator_should_fail()
    {
        var regex = new Regex(@"^\w\d$", RegexOptions.None, TimeSpan.FromSeconds(2));
        Assert.False(_validator3.Validate(new RegexPerson { Surname = "S33", AnotherRegex = regex }).IsValid);
        Assert.False(_validator3.Validate(new RegexPerson { Surname = " 5", AnotherRegex = regex }).IsValid);
    }

    [Fact]
    public void Failure_exposes_regular_expression_placeholder_value()
    {
        var r1 = _validator.Validate(new RegexPerson { Surname = string.Empty });
        var e1 = Assert.Single(r1.Errors);
        Assert.NotNull(e1.FormattedMessagePlaceholderValues);
        Assert.Equal(@"^\w\d\z", e1.FormattedMessagePlaceholderValues["RegularExpression"]);

        var r2 = _validator2.Validate(new RegexPerson { Surname = string.Empty, Regex = @"^\w\d$" });
        var e2 = Assert.Single(r2.Errors);
        Assert.NotNull(e2.FormattedMessagePlaceholderValues);
        Assert.Equal(@"^\w\d$", e2.FormattedMessagePlaceholderValues["RegularExpression"]);

        var r3 = _validator3.Validate(new RegexPerson
        {
            Surname = string.Empty,
            AnotherRegex = new Regex(@"^\w\d$", RegexOptions.None, TimeSpan.FromSeconds(2)),
        });
        var e3 = Assert.Single(r3.Errors);
        Assert.NotNull(e3.FormattedMessagePlaceholderValues);
        Assert.Equal(@"^\w\d$", e3.FormattedMessagePlaceholderValues["RegularExpression"]);
    }

    [Fact]
    public void Uses_regex_object()
    {
        var validator = new RegexObjectValidator();
        Assert.True(validator.Validate(new RegexPerson { Surname = "S3" }).IsValid);
        Assert.False(validator.Validate(new RegexPerson { Surname = "S33" }).IsValid);
    }

    [Fact]
    public void Uses_lazily_loaded_expression()
    {
        var validator = new LazyConstantRegexValidator();
        Assert.True(validator.Validate(new RegexPerson { Surname = "S3" }).IsValid);
        Assert.False(validator.Validate(new RegexPerson { Surname = "S33" }).IsValid);
    }

    [Fact]
    public void Uses_expression_with_options()
    {
        var compiledValidator = new RegexOptionsValidator();
        Assert.True(compiledValidator.Validate(new RegexPerson { Surname = "S3" }).IsValid);

        var ignoreCaseValidator = new CaseInsensitiveRegexValidator();
        Assert.True(ignoreCaseValidator.Validate(new RegexPerson { Surname = "AbC" }).IsValid);
        Assert.False(ignoreCaseValidator.Validate(new RegexPerson { Surname = "xyz" }).IsValid);
    }

    [Fact]
    public void Uses_generated_regex_static_method()
    {
        var validator = new GeneratedRegexMethodValidator();
        Assert.True(validator.Validate(new RegexPerson { Surname = "S3" }).IsValid);
        Assert.False(validator.Validate(new RegexPerson { Surname = "S3\n" }).IsValid);
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var generatedValidator = new GeneratedRegexMethodValidator();
        var objectValidator = new RegexObjectValidator();
        var person = new RegexPerson { Surname = "S3" };

        // Warm up JIT and static regex instances.
        Assert.True(_validator.Validate(person).IsValid);
        Assert.True(generatedValidator.Validate(person).IsValid);
        Assert.True(objectValidator.Validate(person).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = _validator.Validate(person);
        var r2 = generatedValidator.Validate(person);
        var r3 = objectValidator.Validate(person);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.True(r3.IsValid);
        Assert.Equal(0, after - before);
    }
}
