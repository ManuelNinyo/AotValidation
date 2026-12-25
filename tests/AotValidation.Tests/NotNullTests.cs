#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class NotNullModel
{
    public string? Surname { get; set; }

    public string? FirstName { get; set; }

    public int Id { get; set; }

    public int? NullableInt { get; set; }

    public Guid EntityId { get; set; }

    public Guid? NullableGuid { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public object? Payload { get; set; }
}

internal sealed class NotNullSurnameValidator : AbstractValidator<NotNullModel>
{
    public NotNullSurnameValidator()
    {
        RuleFor(x => x.Surname).NotNull();
    }
}

internal sealed class NotNullFirstNameValidator : AbstractValidator<NotNullModel>
{
    public NotNullFirstNameValidator()
    {
        RuleFor(x => x.FirstName).NotNull();
    }
}

internal sealed class NotNullNonNullableValueTypesValidator : AbstractValidator<NotNullModel>
{
    public NotNullNonNullableValueTypesValidator()
    {
        RuleFor(x => x.Id).NotNull();
        RuleFor(x => x.EntityId).NotNull();
        RuleFor(x => x.CreatedAt).NotNull();
    }
}

internal sealed class NotNullNullableValueTypesValidator : AbstractValidator<NotNullModel>
{
    public NotNullNullableValueTypesValidator()
    {
        RuleFor(x => x.NullableInt).NotNull();
        RuleFor(x => x.NullableGuid).NotNull();
        RuleFor(x => x.UpdatedAt).NotNull();
    }
}

internal sealed class NotNullAllKindsValidator : AbstractValidator<NotNullModel>
{
    public NotNullAllKindsValidator()
    {
        RuleFor(x => x.Surname).NotNull();
        RuleFor(x => x.Id).NotNull();
        RuleFor(x => x.NullableInt).NotNull();
        RuleFor(x => x.Payload).NotNull();
    }
}

public sealed class NotNullTests
{
    [Fact]
    public void NotNull_Passes_WhenReferenceTypeHasValue()
    {
        var validator = new NotNullSurnameValidator();
        var result = validator.Validate(new NotNullModel { Surname = "Foo" });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void NotNull_Fails_WhenReferenceTypeIsNull()
    {
        var validator = new NotNullSurnameValidator();
        var result = validator.Validate(new NotNullModel { Surname = null });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("'Surname' must not be empty.", error.ErrorMessage);
        Assert.Equal("NotNullValidator", error.ErrorCode);
        Assert.Null(error.AttemptedValue);
    }

    [Fact]
    public void NotNull_FormatsPascalCasePropertyNameInErrorMessage()
    {
        var validator = new NotNullFirstNameValidator();
        var result = validator.Validate(new NotNullModel { FirstName = null });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("FirstName", error.PropertyName);
        Assert.Equal("'First Name' must not be empty.", error.ErrorMessage);
    }

    [Fact]
    public void NotNull_DoesNotCrashAndPasses_ForNonNullableValueTypes()
    {
        var validator = new NotNullNonNullableValueTypesValidator();
        var result = validator.Validate(new NotNullModel());

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void NotNull_Fails_WhenNullableValueTypesAreNull()
    {
        var validator = new NotNullNullableValueTypesValidator();
        var result = validator.Validate(new NotNullModel());

        Assert.False(result.IsValid);
        Assert.Equal(3, result.Errors.Count);
        Assert.Equal("'Nullable Int' must not be empty.", result.Errors[0].ErrorMessage);
        Assert.Equal("'Nullable Guid' must not be empty.", result.Errors[1].ErrorMessage);
        Assert.Equal("'Updated At' must not be empty.", result.Errors[2].ErrorMessage);
    }

    [Fact]
    public void NotNull_Passes_WhenNullableValueTypesHaveDefaultUnderlyingValues()
    {
        var validator = new NotNullNullableValueTypesValidator();
        var result = validator.Validate(new NotNullModel
        {
            NullableInt = 0,
            NullableGuid = Guid.Empty,
            UpdatedAt = default(DateTime),
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void NotNull_HappyPath_AllocatesZeroBytes()
    {
        var validator = new NotNullAllKindsValidator();
        var model = new NotNullModel
        {
            Surname = "Ada",
            Id = 42,
            NullableInt = 0,
            Payload = new object(),
        };

        _ = validator.Validate(model);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(model);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }
}
