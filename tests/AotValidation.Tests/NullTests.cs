#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class NullModel
{
    public string? Surname { get; set; }

    public string? FirstName { get; set; }

    public int Id { get; set; }

    public int? NullableInt { get; set; }

    public Guid? NullableGuid { get; set; }

    public object? Payload { get; set; }
}

internal sealed class NullSurnameValidator : AbstractValidator<NullModel>
{
    public NullSurnameValidator()
    {
        RuleFor(x => x.Surname).Null();
    }
}

internal sealed class NullFirstNameValidator : AbstractValidator<NullModel>
{
    public NullFirstNameValidator()
    {
        RuleFor(x => x.FirstName).Null();
    }
}

internal sealed class NullNonNullableIntValidator : AbstractValidator<NullModel>
{
    public NullNonNullableIntValidator()
    {
        RuleFor(x => x.Id).Null();
    }
}

internal sealed class NullNullableValueTypesValidator : AbstractValidator<NullModel>
{
    public NullNullableValueTypesValidator()
    {
        RuleFor(x => x.NullableInt).Null();
        RuleFor(x => x.NullableGuid).Null();
    }
}

internal sealed class NullAllReferenceAndNullableValidator : AbstractValidator<NullModel>
{
    public NullAllReferenceAndNullableValidator()
    {
        RuleFor(x => x.Surname).Null();
        RuleFor(x => x.NullableInt).Null();
        RuleFor(x => x.Payload).Null();
    }
}

public sealed class NullTests
{
    [Fact]
    public void Null_Fails_WhenReferenceTypeHasValue()
    {
        var validator = new NullSurnameValidator();
        var result = validator.Validate(new NullModel { Surname = "Foo" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("'Surname' must be empty.", error.ErrorMessage);
        Assert.Equal("NullValidator", error.ErrorCode);
        Assert.Equal("Foo", error.AttemptedValue);
    }

    [Fact]
    public void Null_Passes_WhenReferenceTypeIsNull()
    {
        var validator = new NullSurnameValidator();
        var result = validator.Validate(new NullModel { Surname = null });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Null_FormatsPascalCasePropertyNameInErrorMessage()
    {
        var validator = new NullFirstNameValidator();
        var result = validator.Validate(new NullModel { FirstName = "Ada" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("FirstName", error.PropertyName);
        Assert.Equal("'First Name' must be empty.", error.ErrorMessage);
    }

    [Fact]
    public void Null_DoesNotCrashAndAlwaysFails_ForNonNullableValueType()
    {
        var validator = new NullNonNullableIntValidator();
        var result = validator.Validate(new NullModel { Id = 0 });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Id", error.PropertyName);
        Assert.Equal("'Id' must be empty.", error.ErrorMessage);
        Assert.Equal("NullValidator", error.ErrorCode);
        Assert.Equal(0, error.AttemptedValue);
    }

    [Fact]
    public void Null_Passes_WhenNullableValueTypesAreNull()
    {
        var validator = new NullNullableValueTypesValidator();
        var result = validator.Validate(new NullModel());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Null_Fails_WhenNullableValueTypesHaveValue()
    {
        var validator = new NullNullableValueTypesValidator();
        var result = validator.Validate(new NullModel { NullableInt = 0, NullableGuid = Guid.Empty });

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("'Nullable Int' must be empty.", result.Errors[0].ErrorMessage);
        Assert.Equal("'Nullable Guid' must be empty.", result.Errors[1].ErrorMessage);
    }

    [Fact]
    public void Null_HappyPath_AllocatesZeroBytes()
    {
        var validator = new NullAllReferenceAndNullableValidator();
        var model = new NullModel { Surname = null, NullableInt = null, Payload = null };

        _ = validator.Validate(model);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(model);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }
}
