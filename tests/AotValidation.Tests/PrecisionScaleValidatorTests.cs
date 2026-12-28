#pragma warning disable MA0048 // Test fixtures colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class PrecisionScalePerson
{
    public decimal Discount { get; set; }

    public decimal? NullableDiscount { get; set; }
}

internal sealed class PrecisionScale42Validator : AbstractValidator<PrecisionScalePerson>
{
    public PrecisionScale42Validator()
    {
        RuleFor(x => x.Discount).PrecisionScale(4, 2, false);
    }
}

internal sealed class PrecisionScale42NullableValidator : AbstractValidator<PrecisionScalePerson>
{
    public PrecisionScale42NullableValidator()
    {
        RuleFor(x => x.NullableDiscount).PrecisionScale(4, 2, false);
    }
}

internal sealed class PrecisionScale22Validator : AbstractValidator<PrecisionScalePerson>
{
    public PrecisionScale22Validator()
    {
        RuleFor(x => x.Discount).PrecisionScale(2, 2, false);
    }
}

internal sealed class PrecisionScale42IgnoreTrailingZerosValidator : AbstractValidator<PrecisionScalePerson>
{
    public PrecisionScale42IgnoreTrailingZerosValidator()
    {
        RuleFor(x => x.Discount).PrecisionScale(4, 2, true);
    }
}

public sealed class PrecisionScaleValidatorTests
{
    [Fact]
    public void Scale_precision_should_be_valid()
    {
        var validator = new PrecisionScale42Validator();

        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 12.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 2.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = -2.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 0.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 0.04M }).IsValid);
    }

    [Fact]
    public void Scale_precision_should_be_valid_nullable()
    {
        var validator = new PrecisionScale42NullableValidator();

        Assert.True(validator.Validate(new PrecisionScalePerson { NullableDiscount = 12.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { NullableDiscount = 2.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { NullableDiscount = -2.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { NullableDiscount = 0.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { NullableDiscount = null }).IsValid);
    }

    [Fact]
    public void Scale_precision_should_not_be_valid()
    {
        var validator = new PrecisionScale42Validator();

        var result = validator.Validate(new PrecisionScalePerson { Discount = 123.456778m });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 9 digits and 6 decimals were found.", result.Errors[0].ErrorMessage);
        Assert.Equal("ScalePrecisionValidator", result.Errors[0].ErrorCode);

        result = validator.Validate(new PrecisionScalePerson { Discount = 12.3414M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 6 digits and 4 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 1.344M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 4 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 156.3M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 5 digits and 2 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 65.430M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 5 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 0.003M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 4 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 0.030303M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 7 digits and 6 decimals were found.", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Scale_precision_should_not_be_valid_nullable()
    {
        var validator = new PrecisionScale42NullableValidator();

        var result = validator.Validate(new PrecisionScalePerson { NullableDiscount = 123.456778m });
        Assert.False(result.IsValid);
        Assert.Equal("'Nullable Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 9 digits and 6 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { NullableDiscount = 12.3414M });
        Assert.False(result.IsValid);
        Assert.Equal("'Nullable Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 6 digits and 4 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { NullableDiscount = 1.344M });
        Assert.False(result.IsValid);
        Assert.Equal("'Nullable Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 4 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { NullableDiscount = 156.3M });
        Assert.False(result.IsValid);
        Assert.Equal("'Nullable Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 5 digits and 2 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { NullableDiscount = 65.430M });
        Assert.False(result.IsValid);
        Assert.Equal("'Nullable Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 5 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Scale_precision_should_be_valid_when_they_are_equal()
    {
        var validator = new PrecisionScale22Validator();

        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 0.34M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 0.3M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 0M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = -0.34M }).IsValid);
    }

    [Fact]
    public void Scale_precision_should_not_be_valid_when_they_are_equal()
    {
        var validator = new PrecisionScale22Validator();

        var result = validator.Validate(new PrecisionScalePerson { Discount = 123.456778m });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 2 digits in total, with allowance for 2 decimals. 9 digits and 6 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 0.341M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 2 digits in total, with allowance for 2 decimals. 4 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 0.041M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 2 digits in total, with allowance for 2 decimals. 4 digits and 3 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 1.34M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 2 digits in total, with allowance for 2 decimals. 3 digits and 2 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 1M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 2 digits in total, with allowance for 2 decimals. 3 digits and 2 decimals were found.", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Scale_precision_should_be_valid_when_ignoring_trailing_zeroes()
    {
        var validator = new PrecisionScale42IgnoreTrailingZerosValidator();

        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 15.0000000000000000000000000M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 0000000000000000000015.0000000000000000000000000M }).IsValid);
        Assert.True(validator.Validate(new PrecisionScalePerson { Discount = 65.430M }).IsValid);
    }

    [Fact]
    public void Scale_precision_should_not_be_valid_when_ignoring_trailing_zeroes()
    {
        var validator = new PrecisionScale42IgnoreTrailingZerosValidator();

        var result = validator.Validate(new PrecisionScalePerson { Discount = 1565.0M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 6 digits and 2 decimals were found.", result.Errors[0].ErrorMessage);

        result = validator.Validate(new PrecisionScalePerson { Discount = 15.0000000000000000000000001M });
        Assert.False(result.IsValid);
        Assert.Equal("'Discount' must not be more than 4 digits in total, with allowance for 2 decimals. 27 digits and 25 decimals were found.", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Invalid_precision_or_scale_arguments_throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new InvalidScaleValidator());
        Assert.Throws<ArgumentOutOfRangeException>(() => new InvalidPrecisionValidator());
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrecisionLessThanScaleValidator());
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var validator = new PrecisionScale42Validator();
        var nullableValidator = new PrecisionScale42NullableValidator();
        var person = new PrecisionScalePerson { Discount = 12.34M, NullableDiscount = 12.34M };

        // Warm up JIT.
        Assert.True(validator.Validate(person).IsValid);
        Assert.True(nullableValidator.Validate(person).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = validator.Validate(person);
        var r2 = nullableValidator.Validate(person);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.Equal(0, after - before);
    }

#pragma warning disable AOTV001 // Intentionally invalid arguments tested for runtime argument checks.
    private sealed class InvalidScaleValidator : AbstractValidator<PrecisionScalePerson>
    {
        public InvalidScaleValidator() => RuleFor(x => x.Discount).PrecisionScale(4, -1, false);
    }

    private sealed class InvalidPrecisionValidator : AbstractValidator<PrecisionScalePerson>
    {
        public InvalidPrecisionValidator() => RuleFor(x => x.Discount).PrecisionScale(-1, 0, false);
    }

    private sealed class PrecisionLessThanScaleValidator : AbstractValidator<PrecisionScalePerson>
    {
        public PrecisionLessThanScaleValidator() => RuleFor(x => x.Discount).PrecisionScale(2, 4, false);
    }
#pragma warning restore AOTV001
}
