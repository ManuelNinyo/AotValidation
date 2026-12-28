using System.Globalization;
using Xunit;

namespace AotValidation.Tests;

public sealed class CustomMessageFormatTests
{
    internal sealed class Address
    {
        public string? Postcode { get; set; }
    }

    internal sealed class Person
    {
        public int Id { get; set; }
        public string? Surname { get; set; }
        public string? Forename { get; set; }
        public string? Email { get; set; }
        public double Score { get; set; }
        public Address Address { get; set; } = new();
    }

    private sealed class PropertyNamePlaceholderValidator : AbstractValidator<Person>
    {
        public PropertyNamePlaceholderValidator()
        {
            RuleFor(x => x.Surname).NotNull().WithMessage("{PropertyName}");
        }
    }

    private sealed class InstanceLambdaMessageValidator : AbstractValidator<Person>
    {
        public InstanceLambdaMessageValidator()
        {
            RuleFor(x => x.Surname).NotEqual("foo").WithMessage(person => $"was {person.Surname}");
        }
    }

    private sealed class InstanceAndValueLambdaMessageValidator : AbstractValidator<Person>
    {
        public InstanceAndValueLambdaMessageValidator()
        {
            RuleFor(x => x.Surname).NotEqual("foo").WithMessage((person, val) => $"id={person.Id} val={val}");
        }
    }

    private sealed class PropertyValuePlaceholderValidator : AbstractValidator<Person>
    {
        public PropertyValuePlaceholderValidator()
        {
            RuleFor(x => x.Email).Equal("valid@example.com").WithMessage("Was '{PropertyValue}'");
            RuleFor(x => x.Surname).NotNull().WithMessage("Was '{PropertyValue}'");
        }
    }

    private sealed class PropertyPathPlaceholderValidator : AbstractValidator<Person>
    {
        public PropertyPathPlaceholderValidator()
        {
            RuleFor(x => x.Surname).NotNull().WithMessage("{PropertyPath}");
            RuleFor(x => x.Address.Postcode).NotNull().WithMessage("{PropertyPath}");
        }
    }

    private sealed class CustomErrorCodeAndNameValidator : AbstractValidator<Person>
    {
        public CustomErrorCodeAndNameValidator()
        {
            RuleFor(x => x.Surname)
                .NotNull()
                .WithErrorCode("ERR_SURNAME_NULL")
                .Equal("Smith")
                .WithErrorCode("ERR_SURNAME_EQ")
                .WithName("Last Name");

            RuleFor(x => x.Forename)
                .NotNull()
                .OverridePropertyName("FirstName");

            RuleFor(x => x.Email)
                .NotNull()
                .WithName(p => $"EmailFor{p.Id}")
                .WithMessage("Missing {PropertyName}");
        }
    }

    private sealed class FormattedNumberMessageValidator : AbstractValidator<Person>
    {
        public FormattedNumberMessageValidator()
        {
            RuleFor(x => x.Score).GreaterThan(200.0).WithMessage("Score {PropertyValue:0.0} <= {ComparisonValue:0.0}");
        }
    }

    [Fact]
    public void Should_format_custom_message_with_PropertyName()
    {
        var validator = new PropertyNamePlaceholderValidator();
        var result = validator.Validate(new Person());
        Assert.Equal("Surname", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Uses_property_value_in_lambda_message()
    {
        var validator = new InstanceLambdaMessageValidator();
        var result = validator.Validate(new Person { Surname = "foo" });
        Assert.Equal("was foo", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Uses_instance_and_value_in_lambda_message()
    {
        var validator = new InstanceAndValueLambdaMessageValidator();
        var result = validator.Validate(new Person { Id = 42, Surname = "foo" });
        Assert.Equal("id=42 val=foo", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Replaces_propertyvalue_placeholder_and_null_as_empty()
    {
        var validator = new PropertyValuePlaceholderValidator();
        var result = validator.Validate(new Person { Email = "foo", Surname = null });
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Was 'foo'", result.Errors[0].ErrorMessage);
        Assert.Equal("Was ''", result.Errors[1].ErrorMessage);
    }

    [Fact]
    public void Includes_property_path()
    {
        var validator = new PropertyPathPlaceholderValidator();
        var result = validator.Validate(new Person { Surname = null, Address = new Address { Postcode = null } });
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Surname", result.Errors[0].ErrorMessage);
        Assert.Equal("Address.Postcode", result.Errors[1].ErrorMessage);
    }

    [Fact]
    public void Applies_WithErrorCode_WithName_and_OverridePropertyName()
    {
        var validator = new CustomErrorCodeAndNameValidator();
        var result = validator.Validate(new Person { Id = 7 });

        Assert.Equal(4, result.Errors.Count);

        Assert.Equal("Surname", result.Errors[0].PropertyName);
        Assert.Equal("'Last Name' must not be empty.", result.Errors[0].ErrorMessage);
        Assert.Equal("ERR_SURNAME_NULL", result.Errors[0].ErrorCode);

        Assert.Equal("Surname", result.Errors[1].PropertyName);
        Assert.Equal("'Last Name' must be equal to 'Smith'.", result.Errors[1].ErrorMessage);
        Assert.Equal("ERR_SURNAME_EQ", result.Errors[1].ErrorCode);

        Assert.Equal("FirstName", result.Errors[2].PropertyName);
        Assert.Equal("'Forename' must not be empty.", result.Errors[2].ErrorMessage);

        Assert.Equal("Email", result.Errors[3].PropertyName);
        Assert.Equal("Missing EmailFor7", result.Errors[3].ErrorMessage);
    }

    [Fact]
    public void Formats_placeholders_with_format_specifiers()
    {
        var validator = new FormattedNumberMessageValidator();
        var result = validator.Validate(new Person { Score = 123.45 });
        var expected = string.Create(CultureInfo.CurrentCulture, $"Score {123.45:0.0} <= {200.0:0.0}");
        Assert.Equal(expected, Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Happy_path_with_custom_messages_allocates_zero_bytes()
    {
        var validator = new CustomErrorCodeAndNameValidator();
        var validPerson = new Person
        {
            Id = 1,
            Surname = "Smith",
            Forename = "Jane",
            Email = "jane@example.com",
        };

        // Warm up JIT
        var warmup = validator.Validate(validPerson);
        Assert.True(warmup.IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(validPerson);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(result.IsValid);
        Assert.Equal(0, after - before);
    }
}
