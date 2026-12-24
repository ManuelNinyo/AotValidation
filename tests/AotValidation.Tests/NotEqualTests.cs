#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Linq.Expressions;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class NotEqualPerson
{
    public string? Forename { get; set; }

    public string? Surname { get; set; }

    public int Id { get; set; }

    public Guid ExternalId { get; set; }
}

internal sealed class CustomValueTypeHolder
{
    public CustomValueType Value { get; set; }
}

internal readonly struct CustomValueType : IEquatable<CustomValueType>
{
    public static CustomValueType None => default;

    private readonly int? _value;

    public CustomValueType(int value)
    {
        _value = value;
    }

    public int Value => _value ?? -1;

    public override int GetHashCode() => _value?.GetHashCode() ?? 0;

    public override string ToString() => _value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

    public override bool Equals(object? obj) => obj is CustomValueType other && Equals(other);

    public bool Equals(CustomValueType other) => _value == other._value;

    public static bool operator ==(CustomValueType first, CustomValueType second) => first.Equals(second);

    public static bool operator !=(CustomValueType first, CustomValueType second) => !first.Equals(second);
}

internal sealed class NotEqualConstFooValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualConstFooValidator()
    {
        RuleFor(x => x.Forename).NotEqual("Foo");
    }
}

internal sealed class NotEqualConstBarValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualConstBarValidator()
    {
        RuleFor(x => x.Forename).NotEqual("Bar");
    }
}

internal sealed class NotEqualPropertyValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualPropertyValidator()
    {
        RuleFor(x => x.Forename).NotEqual(x => x.Surname);
    }
}

internal sealed class NotEqualCaseInsensitiveConstValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualCaseInsensitiveConstValidator()
    {
        RuleFor(x => x.Forename).NotEqual("FOO", StringComparer.OrdinalIgnoreCase);
    }
}

internal sealed class NotEqualCaseInsensitivePropertyValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualCaseInsensitivePropertyValidator()
    {
        RuleFor(x => x.Forename).NotEqual(x => x.Surname, StringComparer.OrdinalIgnoreCase);
    }
}

internal sealed class NotEqualOrdinalDefaultValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualOrdinalDefaultValidator()
    {
        RuleFor(x => x.Surname).NotEqual("a");
    }
}

internal sealed class NotEqualCustomValueTypeValidator : AbstractValidator<CustomValueTypeHolder>
{
    public NotEqualCustomValueTypeValidator()
    {
        RuleFor(x => x.Value).NotEqual(CustomValueType.None);
    }
}

internal sealed class NotEqualNullConstValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualNullConstValidator()
    {
        RuleFor(x => x.Forename).NotEqual((string?)null);
    }
}

internal sealed class NotEqualGuidValidator : AbstractValidator<NotEqualPerson>
{
    public NotEqualGuidValidator()
    {
        RuleFor(x => x.ExternalId).NotEqual(Guid.Empty);
    }
}

public sealed class NotEqualTests
{
    [Fact]
    public void When_the_objects_are_equal_then_the_validator_should_fail()
    {
        var validator = new NotEqualConstFooValidator();
        var result = validator.Validate(new NotEqualPerson { Forename = "Foo" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_the_objects_are_not_equal_then_the_validator_should_pass()
    {
        var validator = new NotEqualConstBarValidator();
        var result = validator.Validate(new NotEqualPerson { Forename = "Foo" });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void When_the_validator_fails_the_error_message_should_be_set()
    {
        var validator = new NotEqualConstFooValidator();
        var result = validator.Validate(new NotEqualPerson { Forename = "Foo" });

        var failure = Assert.Single(result.Errors);
        Assert.Equal("Forename", failure.PropertyName);
        Assert.Equal("'Forename' must not be equal to 'Foo'.", failure.ErrorMessage);
        Assert.Equal("Foo", failure.AttemptedValue);
        Assert.Equal("NotEqualValidator", failure.ErrorCode);
    }

    [Fact]
    public void Validates_across_properties()
    {
        var validator = new NotEqualPropertyValidator();

        var invalid = validator.Validate(new NotEqualPerson { Surname = "foo", Forename = "foo" });
        Assert.False(invalid.IsValid);
        Assert.Equal("'Forename' must not be equal to 'foo'.", Assert.Single(invalid.Errors).ErrorMessage);

        var valid = validator.Validate(new NotEqualPerson { Surname = "bar", Forename = "foo" });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void Should_not_be_valid_for_case_insensitive_comparison()
    {
        var validator = new NotEqualCaseInsensitiveConstValidator();
        var result = validator.Validate(new NotEqualPerson { Forename = "foo" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_not_be_valid_for_case_insensitive_comparison_with_expression()
    {
        var validator = new NotEqualCaseInsensitivePropertyValidator();
        var result = validator.Validate(new NotEqualPerson { Forename = "foo", Surname = "FOO" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_handle_custom_value_types_correctly()
    {
        var validator = new NotEqualCustomValueTypeValidator();

        var invalid = validator.Validate(new CustomValueTypeHolder());
        Assert.False(invalid.IsValid);

        var valid = validator.Validate(new CustomValueTypeHolder { Value = new CustomValueType(42) });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void Should_use_ordinal_comparison_by_default()
    {
        var validator = new NotEqualOrdinalDefaultValidator();
        var result = validator.Validate(new NotEqualPerson { Surname = "a\0" });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Null_and_guid_not_equal_semantics()
    {
        var nullValidator = new NotEqualNullConstValidator();
        Assert.False(nullValidator.Validate(new NotEqualPerson { Forename = null }).IsValid);
        Assert.True(nullValidator.Validate(new NotEqualPerson { Forename = "Ada" }).IsValid);

        var guidValidator = new NotEqualGuidValidator();
        Assert.False(guidValidator.Validate(new NotEqualPerson { ExternalId = Guid.Empty }).IsValid);
        Assert.True(guidValidator.Validate(new NotEqualPerson { ExternalId = Guid.NewGuid() }).IsValid);
    }

    [Fact]
    public void Null_expression_throws_argument_null_exception()
    {
        Expression<Func<NotEqualPerson, string?>>? nullExpression = null;
        var builder = new DummyRuleBuilder<NotEqualPerson, string?>();

        Assert.Throws<ArgumentNullException>(() => builder.NotEqual(nullExpression!));
        Assert.Throws<ArgumentNullException>(() => builder.NotEqual(nullExpression!, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes_including_custom_value_types()
    {
        var customValidator = new NotEqualCustomValueTypeValidator();
        var propValidator = new NotEqualPropertyValidator();
        var holder = new CustomValueTypeHolder { Value = new CustomValueType(7) };
        var person = new NotEqualPerson { Forename = "Ada", Surname = "Lovelace" };

        _ = customValidator.Validate(holder);
        _ = propValidator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = customValidator.Validate(holder);
        var r2 = propValidator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
