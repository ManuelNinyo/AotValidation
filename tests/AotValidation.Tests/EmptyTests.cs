#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class EmptyModel
{
    public string? Surname { get; set; }

    public DateTime DateOfBirth { get; set; }

    public int Id { get; set; }

    public int? NullableInt { get; set; }

    public Guid EntityId { get; set; }

    public List<string>? Children { get; set; }

    public string[]? NickNames { get; set; }

    public IEnumerable<string>? LazyStrings { get; set; }

    public object? Payload { get; set; }
}

internal sealed class EmptySurnameValidator : AbstractValidator<EmptyModel>
{
    public EmptySurnameValidator()
    {
        RuleFor(x => x.Surname).Empty();
    }
}

internal sealed class EmptyDateOfBirthValidator : AbstractValidator<EmptyModel>
{
    public EmptyDateOfBirthValidator()
    {
        RuleFor(x => x.DateOfBirth).Empty();
    }
}

internal sealed class EmptyIntValidator : AbstractValidator<EmptyModel>
{
    public EmptyIntValidator()
    {
        RuleFor(x => x.Id).Empty();
    }
}

internal sealed class EmptyNullableIntValidator : AbstractValidator<EmptyModel>
{
    public EmptyNullableIntValidator()
    {
        RuleFor(x => x.NullableInt).Empty();
    }
}

internal sealed class EmptyCollectionsValidator : AbstractValidator<EmptyModel>
{
    public EmptyCollectionsValidator()
    {
        RuleFor(x => x.Children).Empty();
        RuleFor(x => x.NickNames).Empty();
    }
}

internal sealed class EmptyEnumerableValidator : AbstractValidator<EmptyModel>
{
    public EmptyEnumerableValidator()
    {
        RuleFor(x => x.LazyStrings).Empty();
    }
}

internal sealed class EmptyZeroAllocValidator : AbstractValidator<EmptyModel>
{
    public EmptyZeroAllocValidator()
    {
        RuleFor(x => x.Surname).Empty();
        RuleFor(x => x.DateOfBirth).Empty();
        RuleFor(x => x.Id).Empty();
        RuleFor(x => x.NullableInt).Empty();
        RuleFor(x => x.EntityId).Empty();
        RuleFor(x => x.Children).Empty();
        RuleFor(x => x.NickNames).Empty();
        RuleFor(x => x.LazyStrings).Empty();
        RuleFor(x => x.Payload).Empty();
    }
}

public sealed class EmptyTests
{
    [Fact]
    public void Empty_Fails_WhenStringHasValue()
    {
        var validator = new EmptySurnameValidator();
        var result = validator.Validate(new EmptyModel { Surname = "Foo" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("'Surname' must be empty.", error.ErrorMessage);
        Assert.Equal("EmptyValidator", error.ErrorCode);
        Assert.Equal("Foo", error.AttemptedValue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("         ")]
    [InlineData("\t\r\n")]
    public void Empty_Passes_WhenStringIsNullEmptyOrWhitespace(string? surname)
    {
        var validator = new EmptySurnameValidator();
        var result = validator.Validate(new EmptyModel { Surname = surname });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Empty_PassesForDefaultDateTime_FailsForNonDefault()
    {
        var validator = new EmptyDateOfBirthValidator();

        Assert.True(validator.Validate(new EmptyModel { DateOfBirth = default }).IsValid);

        var invalid = validator.Validate(new EmptyModel { DateOfBirth = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Date Of Birth' must be empty.", Assert.Single(invalid.Errors).ErrorMessage);
    }

    [Fact]
    public void Empty_PassesForZeroInt_FailsForNonZeroInt()
    {
        var validator = new EmptyIntValidator();

        Assert.True(validator.Validate(new EmptyModel { Id = 0 }).IsValid);
        Assert.False(validator.Validate(new EmptyModel { Id = 1 }).IsValid);
    }

    [Fact]
    public void Empty_NullableInt_PassesForNull_FailsForZeroAndNonZero()
    {
        var validator = new EmptyNullableIntValidator();

        Assert.True(validator.Validate(new EmptyModel { NullableInt = null }).IsValid);
        Assert.False(validator.Validate(new EmptyModel { NullableInt = 0 }).IsValid);
        Assert.False(validator.Validate(new EmptyModel { NullableInt = 5 }).IsValid);
    }

    [Fact]
    public void Empty_Collections_PassWhenNullOrEmpty_FailWhenPopulated()
    {
        var validator = new EmptyCollectionsValidator();

        Assert.True(validator.Validate(new EmptyModel { Children = [], NickNames = [] }).IsValid);
        Assert.True(validator.Validate(new EmptyModel { Children = null, NickNames = null }).IsValid);

        var invalid = validator.Validate(new EmptyModel { Children = ["A"], NickNames = ["B"] });
        Assert.False(invalid.IsValid);
        Assert.Equal(2, invalid.Errors.Count);
    }

    [Fact]
    public void Empty_LazyIEnumerable_PassesWhenEmpty_FailsWhenNonEmpty()
    {
        var validator = new EmptyEnumerableValidator();

        Assert.True(validator.Validate(new EmptyModel { LazyStrings = EmptyIterator() }).IsValid);
        Assert.False(validator.Validate(new EmptyModel { LazyStrings = NonEmptyIterator() }).IsValid);
    }

    [Fact]
    public void Empty_HappyPath_AllocatesZeroBytes()
    {
        var validator = new EmptyZeroAllocValidator();
        var model = new EmptyModel
        {
            Surname = "   ",
            DateOfBirth = default,
            Id = 0,
            NullableInt = null,
            EntityId = Guid.Empty,
            Children = [],
            NickNames = [],
            LazyStrings = Array.Empty<string>(),
            Payload = string.Empty,
        };

        _ = validator.Validate(model);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(model);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }

    private static IEnumerable<string> EmptyIterator()
    {
        yield break;
    }

    private static IEnumerable<string> NonEmptyIterator()
    {
        yield return "item";
    }
}
