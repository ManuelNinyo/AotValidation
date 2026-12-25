#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class LengthModel
{
    public string? Surname { get; set; }

    public int MinLength { get; set; }

    public int MaxLength { get; set; }
}

internal sealed class LengthRangeValidator : AbstractValidator<LengthModel>
{
    public LengthRangeValidator()
    {
        RuleFor(x => x.Surname).Length(1, 10);
    }
}

internal sealed class LengthSmallRangeValidator : AbstractValidator<LengthModel>
{
    public LengthSmallRangeValidator()
    {
        RuleFor(x => x.Surname).Length(1, 2);
    }
}

internal sealed class LengthBoundsLowerValidator : AbstractValidator<LengthModel>
{
    public LengthBoundsLowerValidator()
    {
        RuleFor(x => x.Surname).Length(4, 5);
    }
}

internal sealed class LengthBoundsUpperValidator : AbstractValidator<LengthModel>
{
    public LengthBoundsUpperValidator()
    {
        RuleFor(x => x.Surname).Length(1, 4);
    }
}

internal sealed class LengthLambdaRangeValidator : AbstractValidator<LengthModel>
{
    public LengthLambdaRangeValidator()
    {
        RuleFor(x => x.Surname).Length(x => x.MinLength, x => x.MaxLength);
    }
}

internal sealed class LengthInvalidArgsValidator : AbstractValidator<LengthModel>
{
    public LengthInvalidArgsValidator()
    {
        RuleFor(x => x.Surname).Length(10, 1);
    }
}

internal sealed class MinLengthValidator : AbstractValidator<LengthModel>
{
    public MinLengthValidator()
    {
        RuleFor(x => x.Surname).MinimumLength(4);
    }
}

internal sealed class MaxLengthValidator : AbstractValidator<LengthModel>
{
    public MaxLengthValidator()
    {
        RuleFor(x => x.Surname).MaximumLength(4);
    }
}

internal sealed class DynamicMinMaxLengthValidator : AbstractValidator<LengthModel>
{
    public DynamicMinMaxLengthValidator()
    {
        RuleFor(x => x.Surname).MinimumLength(x => x.MinLength).MaximumLength(x => x.MaxLength);
    }
}

public sealed class LengthTests
{
    [Fact]
    public void Length_Passes_WhenWithinRangeOrAtBoundsOrNull()
    {
        var rangeValidator = new LengthRangeValidator();
        Assert.True(rangeValidator.Validate(new LengthModel { Surname = "Test" }).IsValid);
        Assert.True(rangeValidator.Validate(new LengthModel { Surname = null }).IsValid);

        var upperValidator = new LengthBoundsUpperValidator();
        Assert.True(upperValidator.Validate(new LengthModel { Surname = "Test" }).IsValid);

        var lowerValidator = new LengthBoundsLowerValidator();
        Assert.True(lowerValidator.Validate(new LengthModel { Surname = "Test" }).IsValid);
    }

    [Fact]
    public void Length_Fails_WhenSmallerOrLargerThanRange_WithExactErrorMessage()
    {
        var lowerValidator = new LengthBoundsLowerValidator();
        Assert.False(lowerValidator.Validate(new LengthModel { Surname = "Tes" }).IsValid);

        var smallValidator = new LengthSmallRangeValidator();
        var result = smallValidator.Validate(new LengthModel { Surname = "Gire and gimble in the wabe" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("'Surname' must be between 1 and 2 characters. You entered 27 characters.", error.ErrorMessage);
        Assert.Equal("LengthValidator", error.ErrorCode);
    }

    [Fact]
    public void Length_LambdaBounds_ValidatesDynamically()
    {
        var validator = new LengthLambdaRangeValidator();

        Assert.True(validator.Validate(new LengthModel { Surname = "Test", MinLength = 1, MaxLength = 10 }).IsValid);
        Assert.True(validator.Validate(new LengthModel { Surname = "Test", MinLength = 1, MaxLength = 4 }).IsValid);
        Assert.True(validator.Validate(new LengthModel { Surname = "Test", MinLength = 4, MaxLength = 5 }).IsValid);
        Assert.True(validator.Validate(new LengthModel { Surname = null, MinLength = 4, MaxLength = 5 }).IsValid);
        Assert.False(validator.Validate(new LengthModel { Surname = "Test", MinLength = 5, MaxLength = 10 }).IsValid);
        Assert.False(validator.Validate(new LengthModel { Surname = "Test", MinLength = 1, MaxLength = 2 }).IsValid);
    }

    [Fact]
    public void Length_ThrowsArgumentOutOfRange_WhenMaxSmallerThanMin()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => new LengthInvalidArgsValidator());
    }

    [Fact]
    public void MinimumLength_FailsWithFluentValidationMessage_AndPassesOnNull()
    {
        var validator = new MinLengthValidator();

        Assert.True(validator.Validate(new LengthModel { Surname = null }).IsValid);
        Assert.True(validator.Validate(new LengthModel { Surname = "abcd" }).IsValid);

        var result = validator.Validate(new LengthModel { Surname = "abc" });
        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("The length of 'Surname' must be at least 4 characters. You entered 3 characters.", error.ErrorMessage);
        Assert.Equal("MinimumLengthValidator", error.ErrorCode);
    }

    [Fact]
    public void MaximumLength_FailsWithFluentValidationMessage_AndPassesOnNull()
    {
        var validator = new MaxLengthValidator();

        Assert.True(validator.Validate(new LengthModel { Surname = null }).IsValid);
        Assert.True(validator.Validate(new LengthModel { Surname = "abcd" }).IsValid);

        var result = validator.Validate(new LengthModel { Surname = "abcde" });
        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("The length of 'Surname' must be 4 characters or fewer. You entered 5 characters.", error.ErrorMessage);
        Assert.Equal("MaximumLengthValidator", error.ErrorCode);
    }

    [Fact]
    public void DynamicMinMaxLength_ValidatesAgainstModelProperties()
    {
        var validator = new DynamicMinMaxLengthValidator();

        Assert.True(validator.Validate(new LengthModel { Surname = "abc", MinLength = 2, MaxLength = 4 }).IsValid);
        Assert.False(validator.Validate(new LengthModel { Surname = "a", MinLength = 2, MaxLength = 4 }).IsValid);
        Assert.False(validator.Validate(new LengthModel { Surname = "abcde", MinLength = 2, MaxLength = 4 }).IsValid);
    }

    [Fact]
    public void Length_HappyPath_AllocatesZeroBytes()
    {
        var rangeValidator = new LengthRangeValidator();
        var lambdaValidator = new LengthLambdaRangeValidator();
        var model = new LengthModel { Surname = "Test", MinLength = 1, MaxLength = 10 };

        _ = rangeValidator.Validate(model);
        _ = lambdaValidator.Validate(model);

        var before1 = GC.GetAllocatedBytesForCurrentThread();
        var r1 = rangeValidator.Validate(model);
        var alloc1 = GC.GetAllocatedBytesForCurrentThread() - before1;

        var before2 = GC.GetAllocatedBytesForCurrentThread();
        var r2 = lambdaValidator.Validate(model);
        var alloc2 = GC.GetAllocatedBytesForCurrentThread() - before2;

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.Equal(0, alloc1);
        Assert.Equal(0, alloc2);
    }
}
