#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Globalization;
using System.Linq.Expressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class GreaterThanOrEqualToConstValidator : AbstractValidator<ComparePerson>
{
    private const int Value = 1;

    public GreaterThanOrEqualToConstValidator()
    {
        RuleFor(x => x.Id).GreaterThanOrEqualTo(Value);
    }
}

internal sealed class GreaterThanOrEqualToPropertyValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanOrEqualToPropertyValidator()
    {
        RuleFor(x => x.Id).GreaterThanOrEqualTo(x => x.AnotherInt);
    }
}

internal sealed class GreaterThanOrEqualToNullableTargetValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanOrEqualToNullableTargetValidator()
    {
        RuleFor(x => x.Id).GreaterThanOrEqualTo(x => x.NullableInt);
    }
}

internal sealed class GreaterThanOrEqualToNullableBothValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanOrEqualToNullableBothValidator()
    {
        RuleFor(x => x.NullableInt).GreaterThanOrEqualTo(x => x.OtherNullableInt);
    }
}

internal sealed class GreaterThanOrEqualToNullableConstValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanOrEqualToNullableConstValidator()
    {
        RuleFor(x => x.NullableInt).GreaterThanOrEqualTo(5);
    }
}

internal sealed class GreaterThanOrEqualToNullableCrossPropertyValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanOrEqualToNullableCrossPropertyValidator()
    {
        RuleFor(x => x.NullableInt).GreaterThanOrEqualTo(x => x.Id);
    }
}

internal sealed class GreaterThanOrEqualToDecimalValidator : AbstractValidator<ComparePerson>
{
    public GreaterThanOrEqualToDecimalValidator()
    {
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(1.2m);
    }
}

public sealed class GreaterThanOrEqualToTests
{
    [Fact]
    public void Should_fail_when_less_than_input()
    {
        var validator = new GreaterThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 0 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_succeed_when_greater_than_input()
    {
        var validator = new GreaterThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 2 });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Should_succeed_when_equal_to_input()
    {
        var validator = new GreaterThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 1 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Should_set_default_error_when_validation_fails()
    {
        var validator = new GreaterThanOrEqualToConstValidator();
        var result = validator.Validate(new ComparePerson { Id = 0 });

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Id", failure.PropertyName);
        Assert.Equal("'Id' must be greater than or equal to '1'.", failure.ErrorMessage);
        Assert.Equal("GreaterThanOrEqualValidator", failure.ErrorCode);
    }

    [Fact]
    public void Validates_with_property()
    {
        var validator = new GreaterThanOrEqualToPropertyValidator();

        var invalid = validator.Validate(new ComparePerson { Id = 0, AnotherInt = 1 });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Id' must be greater than or equal to '1'.", Assert.Single(invalid.Errors).ErrorMessage);

        Assert.True(validator.Validate(new ComparePerson { Id = 1, AnotherInt = 1 }).IsValid);
    }

    [Fact]
    public void Validates_with_nullable_property()
    {
        var validator = new GreaterThanOrEqualToNullableTargetValidator();

        var resultNull = validator.Validate(new ComparePerson { Id = 0, NullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { Id = 0, NullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { Id = 0, NullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { Id = 0, NullableInt = 1 });

        Assert.False(resultNull.IsValid);
        Assert.True(resultLess.IsValid);
        Assert.True(resultEqual.IsValid);
        Assert.False(resultMore.IsValid);
    }

    [Fact]
    public void Validates_nullable_with_nullable_property()
    {
        var validator = new GreaterThanOrEqualToNullableBothValidator();

        var resultPropNull = validator.Validate(new ComparePerson { NullableInt = null, OtherNullableInt = null });
        var resultNull = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = null });
        var resultLess = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = -1 });
        var resultEqual = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 0 });
        var resultMore = validator.Validate(new ComparePerson { NullableInt = 0, OtherNullableInt = 1 });

        Assert.True(resultPropNull.IsValid);
        Assert.False(resultNull.IsValid);
        Assert.True(resultLess.IsValid);
        Assert.True(resultEqual.IsValid);
        Assert.False(resultMore.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null()
    {
        var validator = new GreaterThanOrEqualToNullableConstValidator();
        var result = validator.Validate(new ComparePerson());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null()
    {
        var validator = new GreaterThanOrEqualToNullableConstValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 1 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_localize_value()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            var validator = new GreaterThanOrEqualToDecimalValidator();

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var frResult = validator.Validate(new ComparePerson { Amount = 0m });
            Assert.False(frResult.IsValid);
            Assert.Equal("'Amount' must be greater than or equal to '1,2'.", Assert.Single(frResult.Errors).ErrorMessage);

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var enResult = validator.Validate(new ComparePerson { Amount = 0m });
            Assert.False(enResult.IsValid);
            Assert.Equal("'Amount' must be greater than or equal to '1.2'.", Assert.Single(enResult.Errors).ErrorMessage);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Validates_with_nullable_when_property_is_null_cross_property()
    {
        var validator = new GreaterThanOrEqualToNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { Id = 5 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validates_with_nullable_when_property_not_null_cross_property()
    {
        var validator = new GreaterThanOrEqualToNullableCrossPropertyValidator();
        var result = validator.Validate(new ComparePerson { NullableInt = 1, Id = 5 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Null_expression_throws_argument_null_exception()
    {
        Expression<Func<ComparePerson, int>>? nullExpr = null;
        Expression<Func<ComparePerson, int?>>? nullNullableExpr = null;
        var builder = new DummyRuleBuilder<ComparePerson, int>();
        var nullableBuilder = new DummyRuleBuilder<ComparePerson, int?>();

        Assert.Throws<ArgumentNullException>(() => builder.GreaterThanOrEqualTo(nullExpr!));
        Assert.Throws<ArgumentNullException>(() => builder.GreaterThanOrEqualTo(nullNullableExpr!));
        Assert.Throws<ArgumentNullException>(() => nullableBuilder.GreaterThanOrEqualTo(nullExpr!));
        Assert.Throws<ArgumentNullException>(() => nullableBuilder.GreaterThanOrEqualTo(nullNullableExpr!));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var validator = new GreaterThanOrEqualToDecimalValidator();
        var person = new ComparePerson { Amount = 1.2m };

        _ = validator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
