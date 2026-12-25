#pragma warning disable MA0048 // Test fixtures and validators colocated with test class.
using System.Collections;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal enum SampleGender
{
    Unknown = 0,
    Female = 1,
    Male = 2,
}

internal readonly record struct CustomValueStruct(int Code);

internal sealed class NotEmptyModel
{
    public string? Surname { get; set; }

    public DateTime DateOfBirth { get; set; }

    public int Id { get; set; }

    public int? NullableInt { get; set; }

    public Guid EntityId { get; set; }

    public SampleGender Gender { get; set; }

    public CustomValueStruct CustomStruct { get; set; }

    public List<string>? Children { get; set; }

    public string[]? NickNames { get; set; }

    public ICollection<int>? Numbers { get; set; }

    public IReadOnlyCollection<int>? ReadOnlyNumbers { get; set; }

    public ICollection? NonGenericCollection { get; set; }

    public IEnumerable<string>? LazyStrings { get; set; }

    public IEnumerable? NonGenericSequence { get; set; }

    public object? UntypedPayload { get; set; }

    public NotEmptyReferenceChild? Child { get; set; }
}

internal sealed class NotEmptyReferenceChild
{
    public string? Label { get; set; }
}

internal sealed class NotEmptySurnameValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptySurnameValidator()
    {
        RuleFor(x => x.Surname).NotEmpty();
    }
}

internal sealed class NotEmptyDateOfBirthValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyDateOfBirthValidator()
    {
        RuleFor(x => x.DateOfBirth).NotEmpty();
    }
}

internal sealed class NotEmptyIntValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyIntValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

internal sealed class NotEmptyNullableIntValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyNullableIntValidator()
    {
        RuleFor(x => x.NullableInt).NotEmpty();
    }
}

internal sealed class NotEmptyValueTypesValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyValueTypesValidator()
    {
        RuleFor(x => x.EntityId).NotEmpty();
        RuleFor(x => x.Gender).NotEmpty();
        RuleFor(x => x.CustomStruct).NotEmpty();
    }
}

internal sealed class NotEmptyCollectionsValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyCollectionsValidator()
    {
        RuleFor(x => x.Children).NotEmpty();
        RuleFor(x => x.NickNames).NotEmpty();
        RuleFor(x => x.Numbers).NotEmpty();
        RuleFor(x => x.ReadOnlyNumbers).NotEmpty();
        RuleFor(x => x.NonGenericCollection).NotEmpty();
    }
}

internal sealed class NotEmptyEnumerableValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyEnumerableValidator()
    {
        RuleFor(x => x.LazyStrings).NotEmpty();
    }
}

internal sealed class NotEmptyNonGenericEnumerableValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyNonGenericEnumerableValidator()
    {
        RuleFor(x => x.NonGenericSequence).NotEmpty();
    }
}

internal sealed class NotEmptyObjectAndRefValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyObjectAndRefValidator()
    {
        RuleFor(x => x.UntypedPayload).NotEmpty();
        RuleFor(x => x.Child).NotEmpty();
    }
}

internal sealed class NotEmptyStringArrayRootValidator : AbstractValidator<string[]>
{
    public NotEmptyStringArrayRootValidator()
    {
        RuleFor(x => x).NotEmpty();
    }
}

internal sealed class NotEmptyZeroAllocValidator : AbstractValidator<NotEmptyModel>
{
    public NotEmptyZeroAllocValidator()
    {
        RuleFor(x => x.Surname).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.NullableInt).NotEmpty();
        RuleFor(x => x.DateOfBirth).NotEmpty();
        RuleFor(x => x.EntityId).NotEmpty();
        RuleFor(x => x.Gender).NotEmpty();
        RuleFor(x => x.CustomStruct).NotEmpty();
        RuleFor(x => x.Children).NotEmpty();
        RuleFor(x => x.NickNames).NotEmpty();
        RuleFor(x => x.Numbers).NotEmpty();
        RuleFor(x => x.ReadOnlyNumbers).NotEmpty();
        RuleFor(x => x.LazyStrings).NotEmpty();
        RuleFor(x => x.Child).NotEmpty();
    }
}

public sealed class NotEmptyTests
{
    [Fact]
    public void NotEmpty_Passes_WhenStringHasValue()
    {
        var validator = new NotEmptySurnameValidator();
        var result = validator.Validate(new NotEmptyModel { Surname = "Foo" });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("         ")]
    [InlineData("\t\r\n")]
    public void NotEmpty_Fails_WhenStringIsNullEmptyOrWhitespace(string? surname)
    {
        var validator = new NotEmptySurnameValidator();
        var result = validator.Validate(new NotEmptyModel { Surname = surname });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("'Surname' must not be empty.", error.ErrorMessage);
        Assert.Equal("NotEmptyValidator", error.ErrorCode);
    }

    [Fact]
    public void NotEmpty_FailsForDefaultDateTime_AndPassesForNonDefault()
    {
        var validator = new NotEmptyDateOfBirthValidator();

        var invalid = validator.Validate(new NotEmptyModel { DateOfBirth = default });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Date Of Birth' must not be empty.", Assert.Single(invalid.Errors).ErrorMessage);

        var valid = validator.Validate(new NotEmptyModel { DateOfBirth = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void NotEmpty_FailsForZeroInt_AndPassesForNonZeroInt()
    {
        var validator = new NotEmptyIntValidator();

        Assert.False(validator.Validate(new NotEmptyModel { Id = 0 }).IsValid);
        Assert.True(validator.Validate(new NotEmptyModel { Id = 1 }).IsValid);
    }

    [Fact]
    public void NotEmpty_NullableInt_FailsForNull_PassesForZeroAndNonZero()
    {
        var validator = new NotEmptyNullableIntValidator();

        Assert.False(validator.Validate(new NotEmptyModel { NullableInt = null }).IsValid);
        Assert.True(validator.Validate(new NotEmptyModel { NullableInt = 0 }).IsValid);
        Assert.True(validator.Validate(new NotEmptyModel { NullableInt = 5 }).IsValid);
    }

    [Fact]
    public void NotEmpty_GuidEnumAndCustomStruct_FailOnDefaultAndPassOnNonDefault()
    {
        var validator = new NotEmptyValueTypesValidator();

        var invalid = validator.Validate(new NotEmptyModel());
        Assert.False(invalid.IsValid);
        Assert.Equal(3, invalid.Errors.Count);

        var valid = validator.Validate(new NotEmptyModel
        {
            EntityId = Guid.NewGuid(),
            Gender = SampleGender.Female,
            CustomStruct = new CustomValueStruct(7),
        });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void NotEmpty_Collections_FailWhenEmptyOrNull_PassWhenPopulated()
    {
        var validator = new NotEmptyCollectionsValidator();

        var emptyResult = validator.Validate(new NotEmptyModel
        {
            Children = [],
            NickNames = [],
            Numbers = [],
            ReadOnlyNumbers = [],
            NonGenericCollection = new ArrayList(),
        });
        Assert.False(emptyResult.IsValid);
        Assert.Equal(5, emptyResult.Errors.Count);

        var validResult = validator.Validate(new NotEmptyModel
        {
            Children = ["Alice"],
            NickNames = ["Al"],
            Numbers = [1],
            ReadOnlyNumbers = [2],
            NonGenericCollection = new ArrayList { "item" },
        });
        Assert.True(validResult.IsValid);
    }

    [Fact]
    public void NotEmpty_LazyIEnumerable_FailsWhenEmpty_PassesWhenNonEmpty()
    {
        var validator = new NotEmptyEnumerableValidator();

        Assert.False(validator.Validate(new NotEmptyModel { LazyStrings = EmptyIterator() }).IsValid);
        Assert.True(validator.Validate(new NotEmptyModel { LazyStrings = NonEmptyIterator() }).IsValid);
    }

    [Fact]
    public void NotEmpty_NonGenericIEnumerable_FailsWhenEmpty_PassesWhenNonEmpty()
    {
        var validator = new NotEmptyNonGenericEnumerableValidator();

        Assert.False(validator.Validate(new NotEmptyModel { NonGenericSequence = EmptyNonGenericIterator() }).IsValid);
        Assert.True(validator.Validate(new NotEmptyModel { NonGenericSequence = NonEmptyNonGenericIterator() }).IsValid);
    }

    [Fact]
    public void NotEmpty_RootArrayModel_FailsWhenEmpty_PassesWhenNonEmpty()
    {
        var validator = new NotEmptyStringArrayRootValidator();

        Assert.False(validator.Validate([]).IsValid);
        Assert.True(validator.Validate(["one"]).IsValid);
    }

    [Fact]
    public void NotEmpty_UntypedObjectAndReferenceType_HandleRuntimeTypes()
    {
        var validator = new NotEmptyObjectAndRefValidator();

        Assert.False(validator.Validate(new NotEmptyModel { UntypedPayload = "   ", Child = null }).IsValid);
        Assert.False(validator.Validate(new NotEmptyModel { UntypedPayload = new List<int>(), Child = new NotEmptyReferenceChild() }).IsValid);
        Assert.True(validator.Validate(new NotEmptyModel { UntypedPayload = "ok", Child = new NotEmptyReferenceChild() }).IsValid);
    }

    [Fact]
    public void NotEmpty_HappyPath_AllocatesZeroBytes()
    {
        var validator = new NotEmptyZeroAllocValidator();
        var model = new NotEmptyModel
        {
            Surname = "Ada",
            Id = 1,
            NullableInt = 0,
            DateOfBirth = new DateTime(1990, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            EntityId = Guid.NewGuid(),
            Gender = SampleGender.Female,
            CustomStruct = new CustomValueStruct(10),
            Children = ["Child"],
            NickNames = ["Nick"],
            Numbers = [1],
            ReadOnlyNumbers = [2],
            LazyStrings = ["BackedByArray"],
            Child = new NotEmptyReferenceChild(),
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

    private static IEnumerable EmptyNonGenericIterator()
    {
        yield break;
    }

    private static IEnumerable NonEmptyNonGenericIterator()
    {
        yield return 1;
    }
}
