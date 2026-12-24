#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class ExactLengthModel
{
    public string? Surname { get; set; }

    public int RequiredLength { get; set; }
}

internal sealed class LengthExact4Validator : AbstractValidator<ExactLengthModel>
{
    public LengthExact4Validator()
    {
        RuleFor(x => x.Surname).Length(4);
    }
}

internal sealed class LengthExact2Validator : AbstractValidator<ExactLengthModel>
{
    public LengthExact2Validator()
    {
        RuleFor(x => x.Surname).Length(2);
    }
}

internal sealed class ExactLength4Validator : AbstractValidator<ExactLengthModel>
{
    public ExactLength4Validator()
    {
        RuleFor(x => x.Surname).ExactLength(4);
    }
}

internal sealed class ExactLengthLambdaValidator : AbstractValidator<ExactLengthModel>
{
    public ExactLengthLambdaValidator()
    {
        RuleFor(x => x.Surname).ExactLength(x => x.RequiredLength);
    }
}

internal sealed class ExactLengthNegativeArgsValidator : AbstractValidator<ExactLengthModel>
{
    public ExactLengthNegativeArgsValidator()
    {
        RuleFor(x => x.Surname).ExactLength(-1);
    }
}

public sealed class ExactLengthTests
{
    [Fact]
    public void LengthSingleArg_PassesWhenExactLengthOrNull_FailsOtherwise()
    {
        var validator = new LengthExact4Validator();

        Assert.True(validator.Validate(new ExactLengthModel { Surname = "test" }).IsValid);
        Assert.True(validator.Validate(new ExactLengthModel { Surname = null }).IsValid);
        Assert.False(validator.Validate(new ExactLengthModel { Surname = "te" }).IsValid);
        Assert.False(validator.Validate(new ExactLengthModel { Surname = "testing" }).IsValid);
    }

    [Fact]
    public void ExactLength_PassesWhenExactLengthOrNull_FailsOtherwise()
    {
        var validator = new ExactLength4Validator();

        Assert.True(validator.Validate(new ExactLengthModel { Surname = "test" }).IsValid);
        Assert.True(validator.Validate(new ExactLengthModel { Surname = null }).IsValid);
        Assert.False(validator.Validate(new ExactLengthModel { Surname = "te" }).IsValid);
        Assert.False(validator.Validate(new ExactLengthModel { Surname = "testing" }).IsValid);
    }

    [Fact]
    public void ExactLength_WhenFailing_SetsFluentValidationMessageAndErrorCode()
    {
        var validator = new LengthExact2Validator();
        var result = validator.Validate(new ExactLengthModel { Surname = "test" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("ExactLengthValidator", error.ErrorCode);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("test", error.AttemptedValue);
        Assert.Equal("'Surname' must be 2 characters in length. You entered 4 characters.", error.ErrorMessage);
    }

    [Fact]
    public void ExactLength_LambdaOverload_ValidatesDynamically()
    {
        var validator = new ExactLengthLambdaValidator();

        Assert.True(validator.Validate(new ExactLengthModel { Surname = "abcd", RequiredLength = 4 }).IsValid);
        Assert.False(validator.Validate(new ExactLengthModel { Surname = "abc", RequiredLength = 4 }).IsValid);
    }

    [Fact]
    public void ExactLength_NegativeLength_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => new ExactLengthNegativeArgsValidator());
    }

    [Fact]
    public void ExactLength_HappyPath_AllocatesZeroBytes()
    {
        var validator = new ExactLength4Validator();
        var model = new ExactLengthModel { Surname = "test" };

        _ = validator.Validate(model);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(model);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }
}
