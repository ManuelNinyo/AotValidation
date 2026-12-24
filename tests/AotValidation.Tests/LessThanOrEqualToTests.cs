#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Linq.Expressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class LessThanOrEqualToConstValidator : AbstractValidator<ComparePerson>
{
    private const int Value = 1;

    public LessThanOrEqualToConstValidator()
    {
        RuleFor(x => x.Id).LessThanOrEqualTo(Value);
    }
}

internal sealed class LessThanOrEqualToPropertyValidator : AbstractValidator<ComparePerson>
{
    public LessThanOrEqualToPropertyValidator()
    {
        RuleFor(x => x.Id).LessThanOrEqualTo(x => x.AnotherInt);
    }
}

internal sealed class LessThanOrEqualToNullableTargetValidator : AbstractValidator<ComparePerson>
{
    public LessThanOrEqualToNullableTargetValidator()
    {
        RuleFor(x => x.Id).LessThanOrEqualTo(x => x.NullableInt);
    }
}

internal sealed class LessThanOrEqualToNullableBothValidator : AbstractValidator<ComparePerson>
{
    public LessThanOrEqualToNullableBothValidator()
    {
        RuleFor(x => x.NullableInt).LessThanOrEqualTo(x => x.OtherNullableInt);
    }
}

internal sealed class LessThanOrEqualToNullableConstValidator : AbstractValidator<ComparePerson>
{
    public LessThanOrEqualToNullableConstValidator()
    {
        RuleFor(x => x.NullableInt).LessThanOrEqualTo(5);
    }
}

internal sealed class LessThanOrEqualToNullableCrossPropertyValidator : AbstractValidator<ComparePerson>
{
    public LessThanOrEqualToNullableCrossPropertyValidator()
    {
        RuleFor(x => x.NullableInt).LessThanOrEqualTo(x => x.Id);
    }
}

internal sealed class LessThanOrEqualToDoubleValidator : AbstractValidator<ComparePerson>
{
    public LessThanOrEqualToDoubleValidator()
    {
        RuleFor(x => x.Score).LessThanOrEqualTo(5.0);
        RuleFor(x => x.NullableScore).LessThanOrEqualTo(x => x.OtherNullableScore);
    }
}

public sealed class LessThanOrEqualToTests
{
    [Fact]
    public void Should_fail_when_greater_than_input()
    {
        var validator = new LessThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 2 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_succeed_when_less_than_input()
    {
        var validator = new LessThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 0 });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Should_succeed_when_equal_to_input()
    {
        var validator = new LessThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 1 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Should_set_default_error_when_validation_fails()
    {
        var validator = new LessThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 2 });

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Id", failure.PropertyName);
        Assert.Equal("'Id' must be less than or equal to '1'.", failure.ErrorMessage);
        Assert.Equal("LessThanOrEqualValidator", failure.ErrorCode);
    }

    [Fact]
    public void Validates_with_property()
    {
        var validator = new LessThanOrEqualToPropertyValidator();

        var invalid = validator.Validate(new ComparePerson { Id = 1, AnotherInt = 0 });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Id' must be less than or equal to '0'.", Assert.Single(invalid.Errors).ErrorMessage);

        Assert.True(validator.Validate(new ComparePerson { Id = 1, AnotherInt = 1 }).IsValid);
    }

    [Fact]
    public void Validates_with_nullable_property()
    {
        var validator = new LessThanOrEqualToNullableTargetValidator();

        var resultNull = validator.Validate(new ComparePerson { Id = 0, NullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { Id = 0, NullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { Id = 0, NullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { Id = 0, NullableInt = 1 });

        Assert.False(resultNull.IsValid);
        Assert.False(resultLess.IsValid);
        Assert.True(resultEqual.IsValid);
        Assert.True(resultMore.IsValid);
    }

    [Fact]
    public void Validates_nullable_with_nullable_property()
    {
        var validator = new LessThanOrEqualToNullableBothValidator();

        var resultPropNull = validator.Validate(new ComparePerson { NullableInt = null, OtherNullableInt = null });
        var resultNull = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 1 });

        Assert.True(resultPropNull.IsValid);
        Assert.False(resultNull.IsValid);
        Assert.False(resultLess.IsValid);
        Assert.True(resultEqual.IsValid);
        Assert.True(resultMore.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null()
    {
        var validator = new LessThanOrEqualToNullableConstValidator();
        var result = validator.Validate(new ComparePerson());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null()
    {
        var validator = new LessThanOrEqualToNullableConstValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 10 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null_cross_property()
    {
        var validator = new LessThanOrEqualToNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { Id = 5 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null_cross_property()
    {
        var validator = new LessThanOrEqualToNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 10, Id = 5 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validates_double_and_nullable_double()
    {
        var validator = new LessThanOrEqualToDoubleValidator();

        Assert.True(validator.Validate(new ComparePerson { Score = 5.0, NullableScore = 2.0, OtherNullableScore = 2.0 }).IsValid);
        Assert.False(validator.Validate(new ComparePerson { Score = 5.0, NullableScore = 2.0, OtherNullableScore = null }).IsValid);
        Assert.False(validator.Validate(new ComparePerson { Score = 6.0, NullableScore = null, OtherNullableScore = null }).IsValid);
    }

    [Fact]
    public void Null_expression_throws_argument_null_exception()
    {
        Expression<Func<ComparePerson, int>>? nullExpr = null;
        Expression<Func<ComparePerson, int?>>? nullNullableExpr = null;
        var builder = new DummyRuleBuilder<ComparePerson, int>();
        var nullableBuilder = new DummyRuleBuilder<ComparePerson, int?>();

        Assert.Throws<ArgumentNullException>(() => builder.LessThanOrEqualTo(nullExpr!));
        Assert.Throws<ArgumentNullException>(() => builder.LessThanOrEqualTo(nullNullableExpr!));
        Assert.Throws<ArgumentNullException>(() => nullableBuilder.LessThanOrEqualTo(nullExpr!));
        Assert.Throws<ArgumentNullException>(() => nullableBuilder.LessThanOrEqualTo(nullNullableExpr!));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var validator = new LessThanOrEqualToConstValidator();
        var person = new ComparePerson { Id = 1 };

        _ = validator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
