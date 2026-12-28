#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Globalization;
using AotValidation;
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

internal sealed class CustomPerson
{
    public string? Forename { get; set; }

    public string? Surname { get; set; }

    public int Age { get; set; }

    public decimal Balance { get; set; }
}

internal static class CustomRuleHelpers
{
    public static void ValidateAge(int age, ValidationContext<CustomPerson> context)
    {
        if (age < 18)
        {
            context.AddFailure("Must be an adult.");
        }
    }
}

internal sealed class CustomExplicitPropertyValidator : AbstractValidator<CustomPerson>
{
    public CustomExplicitPropertyValidator()
    {
        RuleFor(x => x).Custom((x, context) =>
        {
            context.AddFailure("Surname", "Fail");
        });
    }
}

internal sealed class CustomInferredPropertyValidator : AbstractValidator<CustomPerson>
{
    public CustomInferredPropertyValidator()
    {
        RuleFor(x => x.Surname).Custom((x, context) =>
        {
            context.AddFailure("Error");
        });
    }
}

internal sealed class CustomModelLevelEmptyPropertyValidator : AbstractValidator<CustomPerson>
{
    public CustomModelLevelEmptyPropertyValidator()
    {
        RuleFor(x => x).Custom((x, ctx) => ctx.AddFailure("Foo"));
    }
}

internal sealed class CustomPlaceholderValidator : AbstractValidator<CustomPerson>
{
    public CustomPlaceholderValidator()
    {
        RuleFor(x => x.Forename).Custom((name, context) =>
        {
            context.MessageFormatter.AppendArgument("Foo", "1");
            context.AddFailure("{Foo}");
        });
    }
}

internal sealed class CustomFormattedPlaceholderValidator : AbstractValidator<CustomPerson>
{
    public CustomFormattedPlaceholderValidator()
    {
        RuleFor(x => x.Balance).Custom((balance, context) =>
        {
            if (balance < 0m)
            {
                context.MessageFormatter.AppendArgument("Min", 0m);
                context.AddFailure("'{PropertyName}' must be at least {Min:0.00}.");
            }
        });
    }
}

internal sealed class CustomFailureObjectAndMultipleValidator : AbstractValidator<CustomPerson>
{
    public CustomFailureObjectAndMultipleValidator()
    {
        RuleFor(x => x.Forename).Custom((forename, context) =>
        {
            if (string.IsNullOrEmpty(forename))
            {
                context.AddFailure(new ValidationFailure("Forename", "Forename missing", forename) { ErrorCode = "CUSTOM_01" });
            }

            if (string.IsNullOrEmpty(context.InstanceToValidate.Surname))
            {
                context.AddFailure("Surname", "Surname missing");
            }
        });
    }
}

internal sealed class CustomStaticMethodGroupValidator : AbstractValidator<CustomPerson>
{
    public CustomStaticMethodGroupValidator()
    {
        RuleFor(x => x.Age).Custom(CustomRuleHelpers.ValidateAge);
    }
}

internal sealed class CustomHappyPathValidator : AbstractValidator<CustomPerson>
{
    public CustomHappyPathValidator()
    {
        RuleFor(x => x.Forename).Custom((name, ctx) =>
        {
            if (string.IsNullOrEmpty(name))
            {
                ctx.AddFailure("Forename is required.");
            }
        });

        RuleFor(x => x.Age).Custom(CustomRuleHelpers.ValidateAge);
    }
}

public sealed class CustomValidatorTests
{
    [Fact]
    public void New_Custom_Returns_single_failure()
    {
        var validator = new CustomExplicitPropertyValidator();
        var result = validator.Validate(new CustomPerson());

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("Fail", error.ErrorMessage);
        Assert.Equal("Surname", error.PropertyName);
    }

    [Fact]
    public void New_Custom_When_property_name_omitted_infers_property_name()
    {
        var validator = new CustomInferredPropertyValidator();
        var result = validator.Validate(new CustomPerson());

        var error = Assert.Single(result.Errors);
        Assert.Equal("Surname", error.PropertyName);
        Assert.Equal("Error", error.ErrorMessage);
    }

    [Fact]
    public void New_custom_uses_empty_property_name_for_model_level_rule()
    {
        var validator = new CustomModelLevelEmptyPropertyValidator();
        var result = validator.Validate(new CustomPerson());

        var error = Assert.Single(result.Errors);
        Assert.Equal(string.Empty, error.PropertyName);
        Assert.Equal("Foo", error.ErrorMessage);
    }

    [Fact]
    public void Allows_placeholders()
    {
        var validator = new CustomPlaceholderValidator();
        var result = validator.Validate(new CustomPerson());

        Assert.Equal("1", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Allows_formatted_placeholders_and_property_name()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var validator = new CustomFormattedPlaceholderValidator();
            var result = validator.Validate(new CustomPerson { Balance = -5m });

            var error = Assert.Single(result.Errors);
            Assert.Equal("Balance", error.PropertyName);
            Assert.Equal("'Balance' must be at least 0.00.", error.ErrorMessage);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Supports_validation_failure_overload_and_multiple_failures()
    {
        var validator = new CustomFailureObjectAndMultipleValidator();
        var result = validator.Validate(new CustomPerson());

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Forename", result.Errors[0].PropertyName);
        Assert.Equal("Forename missing", result.Errors[0].ErrorMessage);
        Assert.Equal("CUSTOM_01", result.Errors[0].ErrorCode);
        Assert.Equal("Surname", result.Errors[1].PropertyName);
        Assert.Equal("Surname missing", result.Errors[1].ErrorMessage);
    }

    [Fact]
    public void Supports_static_method_group()
    {
        var validator = new CustomStaticMethodGroupValidator();

        Assert.True(validator.Validate(new CustomPerson { Age = 21 }).IsValid);

        var invalid = validator.Validate(new CustomPerson { Age = 12 });
        Assert.False(invalid.IsValid);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Age", error.PropertyName);
        Assert.Equal("Must be an adult.", error.ErrorMessage);
    }

    [Fact]
    public void Should_throw_when_custom_action_is_null()
    {
        var builder = new DummyRuleBuilder<CustomPerson, string?>();

        Assert.Throws<ArgumentNullException>(() => builder.Custom(null!));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var validator = new CustomHappyPathValidator();
        var person = new CustomPerson { Forename = "Alice", Age = 25 };

        // Warm up JIT and thread-local context pool
        _ = validator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Same(ValidationResult.Valid, result);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
