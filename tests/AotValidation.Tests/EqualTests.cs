#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Linq.Expressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class EqualPerson
{
    public string? Forename { get; set; }

    public string? Surname { get; set; }

    public string NonNullCode { get; set; } = string.Empty;

    public int Id { get; set; }

    public int AnotherInt { get; set; }

    public int? NullableInt { get; set; }

    public int? OtherNullableInt { get; set; }

    public double Score { get; set; }

    public double TargetScore { get; set; }

    public EqualStatus Status { get; set; }
}

internal enum EqualStatus
{
    Inactive = 0,
    Active = 1,
}

internal sealed class CaseInsensitiveStringComparer : IEqualityComparer<string?>
{
    public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);

    public int GetHashCode(string? obj) => obj is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj);
}

internal sealed class EqualConstStringValidator : AbstractValidator<EqualPerson>
{
    public EqualConstStringValidator()
    {
        RuleFor(x => x.Forename).Equal("Foo");
    }
}

internal sealed class EqualOrdinalDefaultValidator : AbstractValidator<EqualPerson>
{
    public EqualOrdinalDefaultValidator()
    {
        RuleFor(x => x.Surname).Equal("a");
    }
}

internal sealed class EqualPropertyValidator : AbstractValidator<EqualPerson>
{
    public EqualPropertyValidator()
    {
        RuleFor(x => x.Surname).Equal(x => x.Forename);
    }
}

internal sealed class EqualCaseInsensitiveConstValidator : AbstractValidator<EqualPerson>
{
    public EqualCaseInsensitiveConstValidator()
    {
        RuleFor(x => x.Surname).Equal("FOO", StringComparer.OrdinalIgnoreCase);
    }
}

internal sealed class EqualCaseInsensitivePropertyValidator : AbstractValidator<EqualPerson>
{
    public EqualCaseInsensitivePropertyValidator()
    {
        RuleFor(x => x.Surname).Equal(x => x.Forename, StringComparer.OrdinalIgnoreCase);
    }
}

internal sealed class EqualNonNullStringWithComparerValidator : AbstractValidator<EqualPerson>
{
    public EqualNonNullStringWithComparerValidator()
    {
        RuleFor(x => x.NonNullCode).Equal("ABC", StringComparer.OrdinalIgnoreCase);
    }
}

internal sealed class EqualCustomNewComparerValidator : AbstractValidator<EqualPerson>
{
    public EqualCustomNewComparerValidator()
    {
        RuleFor(x => x.Forename).Equal("FOO", new CaseInsensitiveStringComparer());
    }
}

internal sealed class EqualNullStringValidator : AbstractValidator<EqualPerson>
{
    public EqualNullStringValidator()
    {
        RuleFor(x => x.Forename).Equal((string?)null);
    }
}

internal sealed class EqualNullableIntValidator : AbstractValidator<EqualPerson>
{
    public EqualNullableIntValidator()
    {
        RuleFor(x => x.NullableInt).Equal(x => x.OtherNullableInt);
    }
}

internal sealed class EqualNullableIntNullConstValidator : AbstractValidator<EqualPerson>
{
    public EqualNullableIntNullConstValidator()
    {
        RuleFor(x => x.NullableInt).Equal((int?)null);
    }
}

internal sealed class EqualPrimitivesValidator : AbstractValidator<EqualPerson>
{
    public EqualPrimitivesValidator()
    {
        RuleFor(x => x.Id).Equal(42);
        RuleFor(x => x.Status).Equal(EqualStatus.Active);
    }
}

internal sealed class EqualDoublePropertyValidator : AbstractValidator<EqualPerson>
{
    public EqualDoublePropertyValidator()
    {
        RuleFor(x => x.Score).Equal(x => x.TargetScore);
    }
}

internal sealed class BridgeEqualValidator : FluentValidation.AbstractValidator<EqualPerson>
{
    public BridgeEqualValidator()
    {
        RuleFor(x => x.Forename).Equal("Foo");
    }
}

public sealed class EqualTests
{
    [Fact]
    public void When_the_objects_are_equal_validation_should_succeed()
    {
        var validator = new EqualConstStringValidator();
        var result = validator.Validate(new EqualPerson { Forename = "Foo" });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void When_the_objects_are_not_equal_validation_should_fail()
    {
        var validator = new EqualConstStringValidator();
        var result = validator.Validate(new EqualPerson { Forename = "Bar" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_validation_fails_the_error_should_be_set()
    {
        var validator = new EqualConstStringValidator();
        var result = validator.Validate(new EqualPerson { Forename = "Bar" });

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Forename", failure.PropertyName);
        Assert.Equal("'Forename' must be equal to 'Foo'.", failure.ErrorMessage);
        Assert.Equal("Bar", failure.AttemptedValue);
        Assert.Equal("EqualValidator", failure.ErrorCode);
    }

    [Fact]
    public void Validates_against_property()
    {
        var validator = new EqualPropertyValidator();

        var invalid = validator.Validate(new EqualPerson { Surname = "foo", Forename = "bar" });
        Assert.False(invalid.IsValid);
        var failure = Assert.Single(invalid.Errors);
        Assert.Equal("Surname", failure.PropertyName);
        Assert.Equal("'Surname' must be equal to 'bar'.", failure.ErrorMessage);

        var valid = validator.Validate(new EqualPerson { Surname = "foo", Forename = "foo" });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void Should_succeed_on_case_insensitive_comparison()
    {
        var validator = new EqualCaseInsensitiveConstValidator();
        var result = validator.Validate(new EqualPerson { Surname = "foo" });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Should_succeed_on_case_insensitive_comparison_using_expression()
    {
        var validator = new EqualCaseInsensitivePropertyValidator();
        var result = validator.Validate(new EqualPerson { Surname = "foo", Forename = "FOO" });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Should_succeed_for_non_nullable_string_with_string_comparer()
    {
        var validator = new EqualNonNullStringWithComparerValidator();

        Assert.True(validator.Validate(new EqualPerson { NonNullCode = "abc" }).IsValid);
        Assert.False(validator.Validate(new EqualPerson { NonNullCode = "xyz" }).IsValid);
    }

    [Fact]
    public void Should_succeed_with_hoisted_custom_comparer_instance()
    {
        var validator = new EqualCustomNewComparerValidator();

        Assert.True(validator.Validate(new EqualPerson { Forename = "foo" }).IsValid);
        Assert.False(validator.Validate(new EqualPerson { Forename = "bar" }).IsValid);
    }

    [Fact]
    public void Should_use_ordinal_comparison_by_default()
    {
        var validator = new EqualOrdinalDefaultValidator();
        var result = validator.Validate(new EqualPerson { Surname = "a\0" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Null_equality_matches_fluent_validation_semantics()
    {
        var nullValidator = new EqualNullStringValidator();
        Assert.True(nullValidator.Validate(new EqualPerson { Forename = null }).IsValid);

        var nonNullResult = nullValidator.Validate(new EqualPerson { Forename = "Foo" });
        Assert.False(nonNullResult.IsValid);
        Assert.Equal("'Forename' must be equal to ''.", Assert.Single(nonNullResult.Errors).ErrorMessage);

        var constValidator = new EqualConstStringValidator();
        Assert.False(constValidator.Validate(new EqualPerson { Forename = null }).IsValid);
    }

    [Fact]
    public void Nullable_int_equality_handles_null_and_values()
    {
        var validator = new EqualNullableIntValidator();
        Assert.True(validator.Validate(new EqualPerson { NullableInt = null, OtherNullableInt = null }).IsValid);
        Assert.True(validator.Validate(new EqualPerson { NullableInt = 5, OtherNullableInt = 5 }).IsValid);
        Assert.False(validator.Validate(new EqualPerson { NullableInt = null, OtherNullableInt = 5 }).IsValid);
        Assert.False(validator.Validate(new EqualPerson { NullableInt = 5, OtherNullableInt = null }).IsValid);

        var nullConstValidator = new EqualNullableIntNullConstValidator();
        Assert.True(nullConstValidator.Validate(new EqualPerson { NullableInt = null }).IsValid);
        Assert.False(nullConstValidator.Validate(new EqualPerson { NullableInt = 5 }).IsValid);
    }

    [Fact]
    public void Primitives_and_enums_validate_correctly()
    {
        var validator = new EqualPrimitivesValidator();

        Assert.True(validator.Validate(new EqualPerson { Id = 42, Status = EqualStatus.Active }).IsValid);

        var invalid = validator.Validate(new EqualPerson { Id = 7, Status = EqualStatus.Inactive });
        Assert.False(invalid.IsValid);
        Assert.Equal(2, invalid.Errors.Count);
        Assert.Equal("'Id' must be equal to '42'.", invalid.Errors[0].ErrorMessage);
        Assert.Equal("'Status' must be equal to 'Active'.", invalid.Errors[1].ErrorMessage);
    }

    [Fact]
    public void Double_nan_equals_nan_matching_fluent_validation()
    {
        var validator = new EqualDoublePropertyValidator();

        Assert.True(validator.Validate(new EqualPerson { Score = double.NaN, TargetScore = double.NaN }).IsValid);
        Assert.False(validator.Validate(new EqualPerson { Score = double.NaN, TargetScore = 1.0 }).IsValid);
    }

    [Fact]
    public void Null_expression_throws_argument_null_exception()
    {
        Expression<Func<EqualPerson, string?>>? nullExpression = null;
        var builder = new DummyRuleBuilder<EqualPerson, string?>();

        Assert.Throws<ArgumentNullException>(() => builder.Equal(nullExpression!));
        Assert.Throws<ArgumentNullException>(() => builder.Equal(nullExpression!, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var constValidator = new EqualPrimitivesValidator();
        var propValidator = new EqualCaseInsensitivePropertyValidator();
        var customValidator = new EqualCustomNewComparerValidator();
        var person = new EqualPerson
        {
            Id = 42,
            Status = EqualStatus.Active,
            Forename = "FOO",
            Surname = "foo",
        };

        _ = constValidator.Validate(person);
        _ = propValidator.Validate(person);
        _ = customValidator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = constValidator.Validate(person);
        var r2 = propValidator.Validate(person);
        var r3 = customValidator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.True(r3.IsValid);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Bridge_validator_equal_works_via_interceptor()
    {
        var validator = new BridgeEqualValidator();

        Assert.True(validator.Validate(new EqualPerson { Forename = "Foo" }).IsValid);

        var invalid = validator.Validate(new EqualPerson { Forename = "Bar" });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Forename' must be equal to 'Foo'.", Assert.Single(invalid.Errors).ErrorMessage);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
