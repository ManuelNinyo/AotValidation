#pragma warning disable MA0048 // Test fixtures colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class StringEnumPerson
{
    public string? GenderString { get; set; }
}

internal sealed class CaseInsensitiveEnumNameValidator : AbstractValidator<StringEnumPerson>
{
    public CaseInsensitiveEnumNameValidator()
    {
        RuleFor(x => x.GenderString).IsEnumName(typeof(EnumGender), false);
    }
}

internal sealed class CaseSensitiveEnumNameValidator : AbstractValidator<StringEnumPerson>
{
    public CaseSensitiveEnumNameValidator()
    {
        RuleFor(x => x.GenderString).IsEnumName(typeof(EnumGender), true);
    }
}

internal sealed class DefaultEnumNameValidator : AbstractValidator<StringEnumPerson>
{
    public DefaultEnumNameValidator()
    {
        RuleFor(x => x.GenderString).IsEnumName(typeof(EnumGender));
    }
}

public sealed class StringEnumValidatorTests
{
    private readonly CaseInsensitiveEnumNameValidator _caseInsensitiveValidator = new();
    private readonly CaseSensitiveEnumNameValidator _caseSensitiveValidator = new();

    [Fact]
    public void IsValidTests_CaseInsensitive_CaseCorrect()
    {
        Assert.True(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = "Female" }).IsValid);
        Assert.True(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = "Male" }).IsValid);
    }

    [Fact]
    public void IsValidTests_CaseInsensitive_CaseIncorrect()
    {
        Assert.True(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = "femAlE" }).IsValid);
        Assert.True(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = "maLe" }).IsValid);
    }

    [Fact]
    public void IsValidTests_CaseSensitive_CaseCorrect()
    {
        var defaultValidator = new DefaultEnumNameValidator();
        Assert.True(_caseSensitiveValidator.Validate(new StringEnumPerson { GenderString = "Female" }).IsValid);
        Assert.True(_caseSensitiveValidator.Validate(new StringEnumPerson { GenderString = "Male" }).IsValid);
        Assert.True(defaultValidator.Validate(new StringEnumPerson { GenderString = "Female" }).IsValid);
    }

    [Fact]
    public void IsValidTests_CaseSensitive_CaseIncorrect()
    {
        var defaultValidator = new DefaultEnumNameValidator();
        Assert.False(_caseSensitiveValidator.Validate(new StringEnumPerson { GenderString = "femAlE" }).IsValid);
        Assert.False(_caseSensitiveValidator.Validate(new StringEnumPerson { GenderString = "maLe" }).IsValid);
        Assert.False(defaultValidator.Validate(new StringEnumPerson { GenderString = "femAlE" }).IsValid);
    }

    [Fact]
    public void When_the_property_is_initialized_with_invalid_string_then_the_validator_should_fail()
    {
        Assert.False(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = "other" }).IsValid);
    }

    [Fact]
    public void When_the_property_is_initialized_with_empty_string_then_the_validator_should_fail()
    {
        Assert.False(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = string.Empty }).IsValid);
    }

    [Fact]
    public void When_the_property_is_initialized_with_null_then_the_validator_should_be_valid()
    {
        Assert.True(_caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = null }).IsValid);
    }

    [Fact]
    public void When_validation_fails_the_default_error_should_be_set()
    {
        var result = _caseInsensitiveValidator.Validate(new StringEnumPerson { GenderString = "invalid" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("'Gender String' has a range of values which does not include 'invalid'.", error.ErrorMessage);
        Assert.Equal("StringEnumValidator", error.ErrorCode);
    }

    [Fact]
    public void When_enumType_is_null_it_should_throw()
    {
        Assert.Throws<ArgumentNullException>(() => new NullEnumTypeValidator());
    }

    [Fact]
    public void When_enumType_is_not_an_enum_it_should_throw()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new NonEnumTypeValidator());
        const string expectedMessage = "The type 'StringEnumPerson' is not an enum and can't be used with IsEnumName. (Parameter 'enumType')";
        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var person = new StringEnumPerson { GenderString = "Female" };
        var mixedCase = new StringEnumPerson { GenderString = "femAlE" };

        // Warm up JIT.
        Assert.True(_caseSensitiveValidator.Validate(person).IsValid);
        Assert.True(_caseInsensitiveValidator.Validate(mixedCase).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = _caseSensitiveValidator.Validate(person);
        var r2 = _caseInsensitiveValidator.Validate(mixedCase);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.Equal(0, after - before);
    }

#pragma warning disable AOTV001 // Intentionally invalid arguments tested for runtime argument checks.
    private sealed class NullEnumTypeValidator : AbstractValidator<StringEnumPerson>
    {
        public NullEnumTypeValidator() => RuleFor(x => x.GenderString).IsEnumName(null!);
    }

    private sealed class NonEnumTypeValidator : AbstractValidator<StringEnumPerson>
    {
        public NonEnumTypeValidator() => RuleFor(x => x.GenderString).IsEnumName(typeof(StringEnumPerson));
    }
#pragma warning restore AOTV001
}
