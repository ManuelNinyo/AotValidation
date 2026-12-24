#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Linq.Expressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class LessThanConstValidator : AbstractValidator<ComparePerson>
{
    private const int Value = 1;

    public LessThanConstValidator()
    {
        RuleFor(x => x.Id).LessThan(Value);
    }
}

internal sealed class LessThanPropertyValidator : AbstractValidator<ComparePerson>
{
    public LessThanPropertyValidator()
    {
        RuleFor(x => x.Id).LessThan(x => x.AnotherInt);
    }
}

internal sealed class LessThanNullableTargetValidator : AbstractValidator<ComparePerson>
{
    public LessThanNullableTargetValidator()
    {
        RuleFor(x => x.Id).LessThan(x => x.NullableInt);
    }
}

internal sealed class LessThanNullableBothValidator : AbstractValidator<ComparePerson>
{
    public LessThanNullableBothValidator()
    {
        RuleFor(x => x.NullableInt).LessThan(x => x.OtherNullableInt);
    }
}

internal sealed class LessThanNullableConstValidator : AbstractValidator<ComparePerson>
{
    public LessThanNullableConstValidator()
    {
        RuleFor(x => x.NullableInt).LessThan(5);
    }
}

internal sealed class LessThanNullableCrossPropertyValidator : AbstractValidator<ComparePerson>
{
    public LessThanNullableCrossPropertyValidator()
    {
        RuleFor(x => x.NullableInt).LessThan(x => x.Id);
    }
}

internal sealed class LessThanDoubleValidator : AbstractValidator<ComparePerson>
{
    public LessThanDoubleValidator()
    {
        RuleFor(x => x.Score).LessThan(10.0);
        RuleFor(x => x.NullableScore).LessThan(x => x.OtherNullableScore);
    }
}

public sealed class LessThanTests
{
    [Fact]
    public void Should_fail_when_greater_than_input()
    {
        var validator = new LessThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 2 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_succeed_when_less_than_input()
    {
        var validator = new LessThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 0 });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Should_fail_when_equal_to_input()
    {
        var validator = new LessThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 1 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_set_default_validation_message_when_validation_fails()
    {
        var validator = new LessThanConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 2 });

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Id", failure.PropertyName);
        Assert.Equal("'Id' must be less than '1'.", failure.ErrorMessage);
        Assert.Equal("LessThanValidator", failure.ErrorCode);
    }

    [Fact]
    public void Validates_against_property()
    {
        var validator = new LessThanPropertyValidator();

        var invalid = validator.Validate(new ComparePerson { Id = 2, AnotherInt = 1 });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Id' must be less than '1'.", Assert.Single(invalid.Errors).ErrorMessage);

        Assert.True(validator.Validate(new ComparePerson { Id = 0, AnotherInt = 1 }).IsValid);
    }

    [Fact]
    public void Should_throw_when_value_to_compare_is_null()
    {
        Expression<Func<ComparePerson, int>>? nullExpression = null;
        var builder = new DummyRuleBuilder<ComparePerson, int>();

        Assert.Throws<ArgumentNullException>(() => builder.LessThan(nullExpression!));
    }

    [Fact]
    public void Validates_with_nullable_property()
    {
        var validator = new LessThanNullableTargetValidator();

        var resultNull = validator.Validate(new ComparePerson { Id = 0, NullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { Id = 0, NullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { Id = 0, NullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { Id = 0, NullableInt = 1 });

        Assert.False(resultNull.IsValid);
        Assert.False(resultLess.IsValid);
        Assert.False(resultEqual.IsValid);
        Assert.True(resultMore.IsValid);
    }

    [Fact]
    public void Validates_nullable_with_nullable_property()
    {
        var validator = new LessThanNullableBothValidator();

        var resultPropNull = validator.Validate(new ComparePerson { NullableInt = null, OtherNullableInt = null });
        var resultNull = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 1 });

        Assert.True(resultPropNull.IsValid);
        Assert.False(resultNull.IsValid);
        Assert.False(resultLess.IsValid);
        Assert.False(resultEqual.IsValid);
        Assert.True(resultMore.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null()
    {
        var validator = new LessThanNullableConstValidator();
        var result = validator.Validate(new ComparePerson());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null()
    {
        var validator = new LessThanNullableConstValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 10 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_null_cross_property()
    {
        var validator = new LessThanNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { Id = 5 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null_cross_property()
    {
        var validator = new LessThanNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 10, Id = 5 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validates_double_and_nullable_double()
    {
        var validator = new LessThanDoubleValidator();

        Assert.True(validator.Validate(new ComparePerson { Score = 5.0, NullableScore = 1.0, OtherNullableScore = 2.0 }).IsValid);
        Assert.False(validator.Validate(new ComparePerson { Score = 5.0, NullableScore = 1.0, OtherNullableScore = null }).IsValid);
        Assert.False(validator.Validate(new ComparePerson { Score = 10.0, NullableScore = null, OtherNullableScore = null }).IsValid);
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var validator = new LessThanNullableBothValidator();
        var person = new ComparePerson { NullableInt = 1, OtherNullableInt = 5 };

        _ = validator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
