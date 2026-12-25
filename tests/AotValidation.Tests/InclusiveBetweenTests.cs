#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using System.Globalization;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class RangeAddress
{
    public string? Line1 { get; set; }
}

internal sealed class RangeStreetNumberComparer : IComparer<RangeAddress>
{
    public int Compare(RangeAddress? x, RangeAddress? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        return ParseStreetNumber(x.Line1).CompareTo(ParseStreetNumber(y.Line1));
    }

    private static int ParseStreetNumber(string? line)
    {
        if (string.IsNullOrEmpty(line))
        {
            return 0;
        }

        var spaceIndex = line.IndexOf(' ', StringComparison.Ordinal);
        var slice = spaceIndex >= 0 ? line.AsSpan(0, spaceIndex) : line.AsSpan();
        return int.Parse(slice, CultureInfo.InvariantCulture);
    }
}

internal sealed class InclusiveRangeModel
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

internal sealed class InclusiveIntValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveIntValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1, 10);
    }
}

internal sealed class InclusivePrimitivesValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusivePrimitivesValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1, 10);
        RuleFor(x => x.Count).InclusiveBetween(100L, 1000L);
        RuleFor(x => x.Discount).InclusiveBetween(0.0m, 50.5m);
        RuleFor(x => x.Score).InclusiveBetween(0.0, 100.0);
        RuleFor(x => x.Grade).InclusiveBetween('A', 'F');
    }
}

internal sealed class InclusiveStringRangeValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveStringRangeValidator()
    {
        RuleFor(x => x.Surname).InclusiveBetween("aa", "zz");
    }
}

internal sealed class InclusiveStringMessageValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveStringMessageValidator()
    {
        RuleFor(x => x.Surname).InclusiveBetween("bbb", "zzz");
    }
}

internal sealed class InclusiveDateValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveDateValidator()
    {
        RuleFor(x => x.DateOfBirth).InclusiveBetween(
            new DateTime(2009, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2009, 12, 31, 0, 0, 0, DateTimeKind.Utc));
    }
}

internal sealed class InclusiveNullableValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveNullableValidator()
    {
        RuleFor(x => x.NullableInt).InclusiveBetween(1, 5);
        RuleFor(x => x.NullableDate).InclusiveBetween(
            new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2020, 12, 31, 0, 0, 0, DateTimeKind.Utc));
    }
}

internal sealed class InclusiveCustomComparerValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveCustomComparerValidator()
    {
        RuleFor(x => x.Address).InclusiveBetween(
            new RangeAddress { Line1 = "3 Main St." },
            new RangeAddress { Line1 = "10 Main St." },
            new RangeStreetNumberComparer());
    }
}

internal sealed class InclusiveInvalidIntBoundsValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveInvalidIntBoundsValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(10, 1);
    }
}

internal sealed class InclusiveInvalidStringBoundsValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveInvalidStringBoundsValidator()
    {
        RuleFor(x => x.Surname).InclusiveBetween("ccc", "aaa");
    }
}

internal sealed class InclusiveInvalidCharBoundsValidator : AbstractValidator<InclusiveRangeModel>
{
    public InclusiveInvalidCharBoundsValidator()
    {
        RuleFor(x => x.Grade).InclusiveBetween('c', 'a');
    }
}

public sealed class InclusiveBetweenTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(10, true)]
    [InlineData(0, false)]
    [InlineData(11, false)]
    public void InclusiveBetween_Int_ValidatesInclusiveBounds(int id, bool expectedValid)
    {
        var validator = new InclusiveIntValidator();
        var result = validator.Validate(new InclusiveRangeModel { Id = id });

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void InclusiveBetween_Int_SetsExactErrorMessageAndErrorCode()
    {
        var validator = new InclusiveIntValidator();
        var result = validator.Validate(new InclusiveRangeModel { Id = 0 });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Id", error.PropertyName);
        Assert.Equal("'Id' must be between 1 and 10. You entered 0.", error.ErrorMessage);
        Assert.Equal("InclusiveBetweenValidator", error.ErrorCode);
        Assert.Equal(0, error.AttemptedValue);
    }

    [Fact]
    public void InclusiveBetween_ThrowsArgumentOutOfRange_WhenToIsSmallerThanFrom()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => new InclusiveInvalidIntBoundsValidator());
        Assert.Throws<ArgumentOutOfRangeException>(static () => new InclusiveInvalidStringBoundsValidator());
        Assert.Throws<ArgumentOutOfRangeException>(static () => new InclusiveInvalidCharBoundsValidator());
    }

    [Fact]
    public void InclusiveBetween_Primitives_ValidatesDirectComparisonsAndRejectsNaN()
    {
        var validator = new InclusivePrimitivesValidator();

        var valid = validator.Validate(new InclusiveRangeModel
        {
            Id = 5,
            Count = 500L,
            Discount = 25.5m,
            Score = 50.0,
            Grade = 'C',
        });
        Assert.True(valid.IsValid);

        var nanResult = validator.Validate(new InclusiveRangeModel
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
    [InlineData("aa", true)]
    [InlineData("bbb", true)]
    [InlineData("zz", true)]
    [InlineData(null, true)]
    [InlineData("a", false)]
    [InlineData("zzz", false)]
    public void InclusiveBetween_Strings_ValidatesInclusiveBoundsAndAllowsNull(string? surname, bool expectedValid)
    {
        var validator = new InclusiveStringRangeValidator();
        var result = validator.Validate(new InclusiveRangeModel { Surname = surname });

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void InclusiveBetween_Strings_SetsExactErrorMessage()
    {
        var validator = new InclusiveStringMessageValidator();
        var result = validator.Validate(new InclusiveRangeModel { Surname = "aaa" });

        Assert.False(result.IsValid);
        Assert.Equal("'Surname' must be between bbb and zzz. You entered aaa.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void InclusiveBetween_DateTime_ValidatesBoundsWithoutBoxing()
    {
        var validator = new InclusiveDateValidator();

        Assert.True(validator.Validate(new InclusiveRangeModel { DateOfBirth = new DateTime(2009, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.True(validator.Validate(new InclusiveRangeModel { DateOfBirth = new DateTime(2009, 6, 15, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.True(validator.Validate(new InclusiveRangeModel { DateOfBirth = new DateTime(2009, 12, 31, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new InclusiveRangeModel { DateOfBirth = new DateTime(2008, 12, 31, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
        Assert.False(validator.Validate(new InclusiveRangeModel { DateOfBirth = new DateTime(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);
    }

    [Fact]
    public void InclusiveBetween_Nullables_PassWhenNullAndValidateWhenPresent()
    {
        var validator = new InclusiveNullableValidator();

        Assert.True(validator.Validate(new InclusiveRangeModel()).IsValid);
        Assert.True(validator.Validate(new InclusiveRangeModel { NullableInt = 1, NullableDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc) }).IsValid);

        var invalid = validator.Validate(new InclusiveRangeModel { NullableInt = 10, NullableDate = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        Assert.False(invalid.IsValid);
        Assert.Equal(2, invalid.Errors.Count);
    }

    [Fact]
    public void InclusiveBetween_CustomComparer_ValidatesBoundsAndAllowsNull()
    {
        var validator = new InclusiveCustomComparerValidator();

        Assert.True(validator.Validate(new InclusiveRangeModel { Address = null }).IsValid);
        Assert.True(validator.Validate(new InclusiveRangeModel { Address = new RangeAddress { Line1 = "3 Main St." } }).IsValid);
        Assert.True(validator.Validate(new InclusiveRangeModel { Address = new RangeAddress { Line1 = "5 Main St." } }).IsValid);
        Assert.True(validator.Validate(new InclusiveRangeModel { Address = new RangeAddress { Line1 = "10 Main St." } }).IsValid);
        Assert.False(validator.Validate(new InclusiveRangeModel { Address = new RangeAddress { Line1 = "1 Main St." } }).IsValid);
        Assert.False(validator.Validate(new InclusiveRangeModel { Address = new RangeAddress { Line1 = "11 Main St." } }).IsValid);
    }

    [Fact]
    public void InclusiveBetween_HappyPath_AllocatesZeroBytes()
    {
        var primitivesValidator = new InclusivePrimitivesValidator();
        var dateValidator = new InclusiveDateValidator();
        var nullableValidator = new InclusiveNullableValidator();
        var comparerValidator = new InclusiveCustomComparerValidator();

        var model = new InclusiveRangeModel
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
