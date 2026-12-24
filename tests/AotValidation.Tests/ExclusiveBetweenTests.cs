#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class ExclusiveRangeModel
{
    public int Id { get; set; }

    public long Count { get; set; }

    public decimal Discount { get; set; }

    public double Score { get; set; }

    public char Grade { get; set; }

    public string? Surname { get; set; }

    public DateTime DateOfBirth { get; set; }

    public int? NullableInt { get; set; }

    public DateTime? NullableDate { get; set; }

    public RangeAddress? Address { get; set; }
}

internal sealed class ExclusiveIntValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveIntValidator()
    {
        RuleFor(x => x.Id).ExclusiveBetween(1, 10);
    }
}

internal sealed class ExclusivePrimitivesValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusivePrimitivesValidator()
    {
        RuleFor(x => x.Id).ExclusiveBetween(1, 10);
        RuleFor(x => x.Count).ExclusiveBetween(100L, 1000L);
        RuleFor(x => x.Discount).ExclusiveBetween(0.0m, 50.5m);
        RuleFor(x => x.Score).ExclusiveBetween(0.0, 100.0);
        RuleFor(x => x.Grade).ExclusiveBetween('A', 'F');
    }
}

internal sealed class ExclusiveStringRangeValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveStringRangeValidator()
    {
        RuleFor(x => x.Surname).ExclusiveBetween("aa", "zz");
    }
}

internal sealed class ExclusiveStringMessageValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveStringMessageValidator()
    {
        RuleFor(x => x.Surname).ExclusiveBetween("bbb", "zzz");
    }
}

internal sealed class ExclusiveDateValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveDateValidator()
    {
        RuleFor(x => x.DateOfBirth).ExclusiveBetween(
            new DateTime(2009, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2009, 12, 31, 0, 0, 0, DateTimeKind.Utc));
    }
}

internal sealed class ExclusiveNullableValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveNullableValidator()
    {
        RuleFor(x => x.NullableInt).ExclusiveBetween(1, 5);
        RuleFor(x => x.NullableDate).ExclusiveBetween(
            new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2020, 12, 31, 0, 0, 0, DateTimeKind.Utc));
    }
}

internal sealed class ExclusiveCustomComparerValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveCustomComparerValidator()
    {
        RuleFor(x => x.Address).ExclusiveBetween(
            new RangeAddress { Line1 = "3 Main St." },
            new RangeAddress { Line1 = "10 Main St." },
            new RangeStreetNumberComparer());
    }
}

internal sealed class ExclusiveInvalidIntBoundsValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveInvalidIntBoundsValidator()
    {
        RuleFor(x => x.Id).ExclusiveBetween(10, 1);
    }
}

internal sealed class ExclusiveInvalidStringBoundsValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveInvalidStringBoundsValidator()
    {
        RuleFor(x => x.Surname).ExclusiveBetween("ccc", "aaa");
    }
}

internal sealed class ExclusiveInvalidCharBoundsValidator : AbstractValidator<ExclusiveRangeModel>
{
    public ExclusiveInvalidCharBoundsValidator()
    {
        RuleFor(x => x.Grade).ExclusiveBetween('c', 'a');
    }
}

public sealed class ExclusiveBetweenTests
{
    [Theory]
    [InlineData(5, true)]
    [InlineData(2, true)]
    [InlineData(9, true)]
    [InlineData(1, false)]
    [InlineData(10, false)]
    [InlineData(0, false)]
    [InlineData(11, false)]
    public void ExclusiveBetween_Int_ValidatesExclusiveBounds(int id, bool expectedValid)
    {
        var validator = new ExclusiveIntValidator();
        var result = validator.Validate(new ExclusiveRangeModel { Id = id });

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void ExclusiveBetween_Int_SetsExactErrorMessageAndErrorCode()
    {
        var validator = new ExclusiveIntValidator();
        var result = validator.Validate(new ExclusiveRangeModel { Id = 0 });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Id", error.PropertyName);
        Assert.Equal("'Id' must be between 1 and 10 (exclusive). You entered 0.", error.ErrorMessage);
        Assert.Equal("ExclusiveBetweenValidator", error.ErrorCode);
        Assert.Equal(0, error.AttemptedValue);
    }

    [Fact]
    public void ExclusiveBetween_ThrowsArgumentOutOfRange_WhenToIsSmallerThanFrom()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => new ExclusiveInvalidIntBoundsValidator());
        Assert.Throws<ArgumentOutOfRangeException>(static () => new ExclusiveInvalidStringBoundsValidator());
        Assert.Throws<ArgumentOutOfRangeException>(static () => new ExclusiveInvalidCharBoundsValidator());
    }

    [Fact]
    public void ExclusiveBetween_Primitives_ValidatesDirectComparisonsAndRejectsNaN()
    {
        var validator = new ExclusivePrimitivesValidator();

        var valid = validator.Validate(new ExclusiveRangeModel
        {
            Id = 5,
            Count = 500L,
            Discount = 25.5m,
            Score = 50.0,
            Grade = 'C',
        });
        Assert.True(valid.IsValid);

        var nanResult = validator.Validate(new ExclusiveRangeModel
        {
            Id = 5,
            Count = 500L,
            Discount = 25.5m,
            Score = double.NaN,
            Grade = 'C',
        });
        Assert.False(nanResult.IsValid);
        Assert.Equal("Score", Assert.Single(nanResult.Errors).PropertyName);
    }

    [Theory]
    [InlineData("bbb", true)]
    [InlineData(null, true)]
    [InlineData("aa", false)]
    [InlineData("zz", false)]
    [InlineData("a", false)]
    [InlineData("zzz", false)]
    public void ExclusiveBetween_Strings_ValidatesExclusiveBoundsAndAllowsNull(string? surname, bool expectedValid)
    {
        var validator = new ExclusiveStringRangeValidator();
        var result = validator.Validate(new ExclusiveRangeModel { Surname = surname });

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void ExclusiveBetween_Strings_SetsExactErrorMessage()
    {
        var validator = new ExclusiveStringMessageValidator();
        var result = validator.Validate(new ExclusiveRangeModel { Surname = "aaa" });

        Assert.False(result.IsValid);
        Assert.Equal("'Surname' must be between bbb and zzz (exclusive). You entered aaa.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void ExclusiveBetween_DateTime_ValidatesExclusiveBounds()
    {
        var validator = new ExclusiveDateValidator();

        Assert.True(validator.Validate(new ExclusiveRangeModel { DateOfBirth = new DateTime(2009, 6, 15, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { DateOfBirth = new DateTime(2009, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { DateOfBirth = new DateTime(2009, 12, 31, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { DateOfBirth = new DateTime(2008, 12, 31, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
    }

    [Fact]
    public void ExclusiveBetween_Nullables_PassWhenNullAndValidateWhenPresent()
    {
        var validator = new ExclusiveNullableValidator();

        Assert.True(validator.Validate(new ExclusiveRangeModel()).IsValid);
        Assert.True(validator.Validate(new ExclusiveRangeModel { NullableInt = 3, NullableDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { NullableInt = 1, NullableDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { NullableInt = 10, NullableDate = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
    }

    [Fact]
    public void ExclusiveBetween_CustomComparer_ValidatesExclusiveBoundsAndAllowsNull()
    {
        var validator = new ExclusiveCustomComparerValidator();

        Assert.True(validator.Validate(new ExclusiveRangeModel { Address = null }).IsValid);
        Assert.True(validator.Validate(new ExclusiveRangeModel { Address = new RangeAddress { Line1 = "5 Main St." } }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { Address = new RangeAddress { Line1 = "3 Main St." } }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { Address = new RangeAddress { Line1 = "10 Main St." } }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { Address = new RangeAddress { Line1 = "1 Main St." } }).IsValid);
        Assert.False(validator.Validate(new ExclusiveRangeModel { Address = new RangeAddress { Line1 = "11 Main St." } }).IsValid);
    }

    [Fact]
    public void ExclusiveBetween_HappyPath_AllocatesZeroBytes()
    {
        var primitivesValidator = new ExclusivePrimitivesValidator();
        var dateValidator = new ExclusiveDateValidator();
        var nullableValidator = new ExclusiveNullableValidator();
        var comparerValidator = new ExclusiveCustomComparerValidator();

        var model = new ExclusiveRangeModel
        {
            Id = 5,
            Count = 500L,
            Discount = 10.0m,
            Score = 42.5,
            Grade = 'B',
            DateOfBirth = new DateTime(2009, 6, 15, 0, 0, 0, DateTimeKind.Utc),
            NullableInt = 3,
            NullableDate = new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            Address = new RangeAddress { Line1 = "5 Main St." },
        };

        _ = primitivesValidator.Validate(model);
        _ = dateValidator.Validate(model);
        _ = nullableValidator.Validate(model);
        _ = comparerValidator.Validate(model);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = primitivesValidator.Validate(model);
        var r2 = dateValidator.Validate(model);
        var r3 = nullableValidator.Validate(model);
        var r4 = comparerValidator.Validate(model);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(r1.IsValid && r2.IsValid && r3.IsValid && r4.IsValid);
        Assert.Equal(0, allocated);
    }
}
