#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Linq.Expressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class ComparePerson
{
    public int Id { get; set; }

    public int AnotherInt { get; set; }

    public int? NullableInt { get; set; }

    public int? OtherNullableInt { get; set; }

    public decimal Amount { get; set; }

    public double Score { get; set; }

    public double? NullableScore { get; set; }

    public double? OtherNullableScore { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string? Code { get; set; }

    public string? OtherCode { get; set; }
}

internal sealed class GreaterThanConstValidator : AbstractValidator<ComparePerson>
{
    private const int Value = 1;

    public GreaterThanConstValidator()
    {
        RuleFor(x => x.Id).GreaterThan(Value);
    }
}

internal sealed class GreaterThanPropertyValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanPropertyValidator()
    {
        RuleFor(x => x.Id).GreaterThan(x => x.AnotherInt);
    }
}

internal sealed class GreaterThanNullableTargetValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanNullableTargetValidator()
    {
        RuleFor(x => x.Id).GreaterThan(x => x.NullableInt);
    }
}

internal sealed class GreaterThanNullableBothValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanNullableBothValidator()
    {
        RuleFor(x => x.NullableInt).GreaterThan(x => x.OtherNullableInt);
    }
}

internal sealed class GreaterThanNullableConstValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanNullableConstValidator()
    {
        RuleFor(x => x.NullableInt).GreaterThan(5);
    }
}

internal sealed class GreaterThanNullableCrossPropertyValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanNullableCrossPropertyValidator()
    {
        RuleFor(x => x.NullableInt).GreaterThan(x => x.Id);
    }
}

internal sealed class GreaterThanDoubleValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanDoubleValidator()
    {
        RuleFor(x => x.Score).GreaterThan(1.5);
        RuleFor(x => x.NullableScore).GreaterThan(x => x.OtherNullableScore);
    }
}

internal sealed class GreaterThanDateAndStringValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanDateAndStringValidator()
    {
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate);
        RuleFor(x => x.Code).GreaterThan(x => x.OtherCode);
    }
}

public sealed class GreaterThanTests
{
    [Fact]
    public void Should_fail_when_less_than_input()
    {
        var validator = new GreaterThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 0 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_succeed_when_greater_than_input()
    {
        var validator = new GreaterThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 2 });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Should_fail_when_equal_to_input()
    {
        var validator = new GreaterThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 1 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_set_default_error_when_validation_fails()
    {
        var validator = new GreaterThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 0 });

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Id", failure.PropertyName);
        Assert.Equal("'Id' must be greater than '1'.", failure.ErrorMessage);
        Assert.Equal(0, failure.AttemptedValue);
        Assert.Equal("GreaterThanValidator", failure.ErrorCode);
    }

    [Fact]
    public void Validates_with_property()
    {
        var validator = new GreaterThanPropertyValidator();

        var invalid = validator.Validate(new ComparePerson { Id = 0, AnotherInt = 1 });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Id' must be greater than '1'.", Assert.Single(invalid.Errors).ErrorMessage);

        var valid = validator.Validate(new ComparePerson { Id = 2, AnotherInt = 1 });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_property()
    {
        var validator = new GreaterThanNullableTargetValidator();

        var resultNull = validator.Validate(new ComparePerson { Id = 0, NullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { Id = 0, NullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { Id = 0, NullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { Id = 0, NullableInt = 1 });

        Assert.False(resultNull.IsValid);
        Assert.True(resultLess.IsValid);
        Assert.False(resultEqual.IsValid);
        Assert.False(resultMore.IsValid);
    }

    [Fact]
    public void Validates_nullable_with_nullable_property()
    {
        var validator = new GreaterThanNullableBothValidator();

        var resultPropNull = validator.Validate(new ComparePerson { NullableInt = null, OtherNullableInt = null });
        var resultNull = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 1 });

        Assert.True(resultPropNull.IsValid);
        Assert.False(resultNull.IsValid);
        Assert.True(resultLess.IsValid);
        Assert.False(resultEqual.IsValid);
        Assert.False(resultMore.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null()
    {
        var validator = new GreaterThanNullableConstValidator();
        var result = validator.Validate(new ComparePerson());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null()
    {
        var validator = new GreaterThanNullableConstValidator();
        var invalid = validator.Validate(new ComparePerson { NullableInt = 1 });

        Assert.False(invalid.IsValid);
        Assert.Equal("'Nullable Int' must be greater than '5'.", Assert.Single(invalid.Errors).ErrorMessage);
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null_cross_property()
    {
        var validator = new GreaterThanNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { Id = 5 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null_cross_property()
    {
        var validator = new GreaterThanNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 1, Id = 5 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validates_double_nan_dates_and_comparable_reference_types()
    {
        var doubleValidator = new GreaterThanDoubleValidator();
        Assert.True(doubleValidator.Validate(new ComparePerson { Score = 2.0, NullableScore = 3.0, OtherNullableScore = 1.0 }).IsValid);
        Assert.False(doubleValidator.Validate(new ComparePerson { Score = double.NaN, NullableScore = null, OtherNullableScore = null }).IsValid);
        Assert.False(doubleValidator.Validate(new ComparePerson { Score = 2.0, NullableScore = 1.0, OtherNullableScore = null }).IsValid);

        var dateAndStringValidator = new GreaterThanDateAndStringValidator();
        Assert.True(dateAndStringValidator.Validate(new ComparePerson
        {
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 1, 2),
            Code = null,
            OtherCode = "A",
        }).IsValid);
        Assert.False(dateAndStringValidator.Validate(new ComparePerson
        {
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 1, 2),
            Code = "B",
            OtherCode = null,
        }).IsValid);
    }

    [Fact]
    public void Null_expression_throws_argument_null_exception()
    {
        Expression<Func<ComparePerson, int>>? nullExpr = null;
        Expression<Func<ComparePerson, int?>>? nullNullableExpr = null;
        var builder = new DummyRuleBuilder<ComparePerson, int>();
        var nullableBuilder = new DummyRuleBuilder<ComparePerson, int?>();

        Assert.Throws<ArgumentNullException>(() => builder.GreaterThan(nullExpr!));
        Assert.Throws<ArgumentNullException>(() => builder.GreaterThan(nullNullableExpr!));
        Assert.Throws<ArgumentNullException>(() => nullableBuilder.GreaterThan(nullExpr!));
        Assert.Throws<ArgumentNullException>(() => nullableBuilder.GreaterThan(nullNullableExpr!));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var constValidator = new GreaterThanConstValidator();
        var nullableValidator = new GreaterThanNullableBothValidator();
        var doubleValidator = new GreaterThanDoubleValidator();
        var person = new ComparePerson
        {
            Id = 5,
            NullableInt = 10,
            OtherNullableInt = 2,
            Score = 3.5,
            NullableScore = 4.0,
            OtherNullableScore = 1.0,
        };

        _ = constValidator.Validate(person);
        _ = nullableValidator.Validate(person);
        _ = doubleValidator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = constValidator.Validate(person);
        var r2 = nullableValidator.Validate(person);
        var r3 = doubleValidator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.True(r3.IsValid);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
