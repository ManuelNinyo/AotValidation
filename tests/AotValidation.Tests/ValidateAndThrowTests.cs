#pragma warning disable CA1859, MA0048 // Interface-typed local intentionally tests IValidator<T> dispatch; fixtures colocated with test class.
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

internal interface IValidatableSample
{
    int TestInt { get; }
}

internal sealed class ValidatableSample : IValidatableSample
{
    public string? Surname { get; set; }

    public string? Forename { get; set; }

    public int TestInt { get; set; }
}

internal sealed class OverridingSampleValidator : AbstractValidator<ValidatableSample>
{
    public override ValidationResult Validate(ValidatableSample instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        List<ValidationFailure>? errors = null;
        if (instance.Surname is null)
        {
            errors = [new ValidationFailure(nameof(ValidatableSample.Surname), "'Surname' must not be empty.")];
        }

        if (instance.Forename is null)
        {
            errors ??= [];
            errors.Add(new ValidationFailure(nameof(ValidatableSample.Forename), "'Forename' must not be empty."));
        }

        return errors is null ? ValidationResult.Valid : new ValidationResult(errors);
    }
}

internal sealed class InterfaceSampleValidator : AbstractValidator<IValidatableSample>
{
    public override ValidationResult Validate(IValidatableSample instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (instance.TestInt < 1)
        {
            return new ValidationResult([new ValidationFailure(nameof(IValidatableSample.TestInt), "'Test Int' must be greater than or equal to '1'.")]);
        }

        return ValidationResult.Valid;
    }
}

internal sealed class OverridingBridgeSampleValidator : FluentValidation.AbstractValidator<ValidatableSample>
{
    public override FluentValidation.Results.ValidationResult Validate(ValidatableSample instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (instance.Surname is null)
        {
            return new FluentValidation.Results.ValidationResult([
                new FluentValidation.Results.ValidationFailure(nameof(ValidatableSample.Surname), "'Surname' must not be empty."),
            ]);
        }

        return FluentValidation.Results.ValidationResult.Valid;
    }
}

public sealed class ValidateAndThrowTests
{
    [Fact]
    public void Throws_exception_when_invalid()
    {
        var validator = new OverridingSampleValidator();

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(new ValidatableSample()));

        Assert.Equal(2, ex.Errors.Count());
    }

    [Fact]
    public void Does_not_throw_when_valid()
    {
        var validator = new OverridingSampleValidator();

        var exception = Record.Exception(() => validator.ValidateAndThrow(new ValidatableSample { Surname = "Ada", Forename = "Lovelace" }));

        Assert.Null(exception);
    }

    [Fact]
    public void Throws_ArgumentNullException_when_instance_is_null()
    {
        var validator = new OverridingSampleValidator();

        Assert.Throws<ArgumentNullException>(() => validator.ValidateAndThrow(null!));
    }

    [Fact]
    public void Populates_errors()
    {
        var validator = new OverridingSampleValidator();

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(new ValidatableSample { Forename = "Ada" }));

        var error = Assert.Single(ex.Errors);
        Assert.Equal("Surname", error.PropertyName);
    }

    [Fact]
    public void ToString_provides_error_details_matching_FluentValidation_format()
    {
        var validator = new OverridingSampleValidator();

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(new ValidatableSample()));

        var expected = "AotValidation.ValidationException: Validation failed: "
            + Environment.NewLine
            + " -- Surname: 'Surname' must not be empty. Severity: Error"
            + Environment.NewLine
            + " -- Forename: 'Forename' must not be empty. Severity: Error";
        Assert.StartsWith(expected, ex.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ValidationException_provides_correct_message_when_appendDefaultMessage_true()
    {
        const string userMessage = "exception occurred during testing";
        var validationFailures = new List<ValidationFailure> { new("test", "test") };
        var exception = new ValidationException(validationFailures);
        var exceptionWithUserMessage = new ValidationException(userMessage, validationFailures, appendDefaultMessage: true);

        Assert.Equal($"{userMessage} {exception.Message}", exceptionWithUserMessage.Message);
        Assert.Single(exceptionWithUserMessage.Errors);
    }

    [Fact]
    public void ValidationException_provides_correct_message_when_appendDefaultMessage_false()
    {
        const string userMessage = "exception occurred during testing";
        var validationFailures = new List<ValidationFailure> { new("test", "test") };
        var exceptionWithUserMessage = new ValidationException(userMessage, validationFailures, appendDefaultMessage: false);

        Assert.Equal(userMessage, exceptionWithUserMessage.Message);
        Assert.Single(exceptionWithUserMessage.Errors);
    }

    [Fact]
    public void ValidationException_AllConstructors_BehaveCorrectly()
    {
        var defaultEx = new ValidationException();
        Assert.Equal("Validation failed.", defaultEx.Message);
        Assert.Empty(defaultEx.Errors);

        var msgEx = new ValidationException("Custom error");
        Assert.Equal("Custom error", msgEx.Message);
        Assert.Empty(msgEx.Errors);

        var inner = new InvalidOperationException("Inner");
        var innerEx = new ValidationException("Outer", inner);
        Assert.Equal("Outer", innerEx.Message);
        Assert.Same(inner, innerEx.InnerException);
        Assert.Empty(innerEx.Errors);

        var failures = new[]
        {
            new ValidationFailure("P1", "Warn msg") { Severity = Severity.Warning },
            new ValidationFailure("P2", "Info msg") { Severity = Severity.Info },
        };
        var msgAndErrorsEx = new ValidationException("Header", failures);
        Assert.Equal("Header", msgAndErrorsEx.Message);
        Assert.Equal(2, msgAndErrorsEx.Errors.Count());

        var errorsOnlyEx = new ValidationException(failures);
        Assert.Equal(
            "Validation failed: "
            + Environment.NewLine
            + " -- P1: Warn msg Severity: Warning"
            + Environment.NewLine
            + " -- P2: Info msg Severity: Info",
            errorsOnlyEx.Message);

        var emptyErrorsEx = new ValidationException([]);
        Assert.Equal("Validation failed: ", emptyErrorsEx.Message);
        Assert.Empty(emptyErrorsEx.Errors);

        Assert.Throws<ArgumentNullException>(() => new ValidationException((IEnumerable<ValidationFailure>)null!));
        Assert.Throws<ArgumentNullException>(() => new ValidationException("Header", null!, appendDefaultMessage: true));
    }

    [Fact]
    public void Throws_when_calling_validator_as_interface()
    {
#pragma warning disable AOTV001 // Intentionally testing contravariant IValidator<T>.ValidateAndThrow dispatch.
        IValidator<ValidatableSample> validator = new InterfaceSampleValidator();
        var sample = new ValidatableSample { TestInt = 0 };

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(sample));
        Assert.Single(ex.Errors);
#pragma warning restore AOTV001
    }

    [Fact]
    public void Bridge_ValidateAndThrow_And_ValidationException_MatchCoreSemantics()
    {
        var validator = new OverridingBridgeSampleValidator();

        Assert.Null(Record.Exception(() => validator.ValidateAndThrow(new ValidatableSample { Surname = "Ada" })));

        var ex = Assert.Throws<FluentValidation.ValidationException>(() => validator.ValidateAndThrow(new ValidatableSample()));
        Assert.IsAssignableFrom<ValidationException>(ex);
        var error = Assert.Single(ex.Errors);
        Assert.Equal("Surname", error.PropertyName);

        var expectedPrefix = "FluentValidation.ValidationException: Validation failed: "
            + Environment.NewLine
            + " -- Surname: 'Surname' must not be empty. Severity: Error";
        Assert.StartsWith(expectedPrefix, ex.ToString(), StringComparison.Ordinal);

        var customAppend = new FluentValidation.ValidationException(
            "Custom",
            [new FluentValidation.Results.ValidationFailure("P", "M")],
            appendDefaultMessage: true);
        Assert.Equal($"Custom Validation failed: {Environment.NewLine} -- P: M Severity: Error", customAppend.Message);

        var customNoAppend = new FluentValidation.ValidationException(
            "Custom",
            [new FluentValidation.Results.ValidationFailure("P", "M")],
            appendDefaultMessage: false);
        Assert.Equal("Custom", customNoAppend.Message);

        Assert.Equal("Validation failed.", new FluentValidation.ValidationException().Message);
        Assert.Equal("Msg", new FluentValidation.ValidationException("Msg").Message);
        var inner = new InvalidOperationException("Boom");
        Assert.Same(inner, new FluentValidation.ValidationException("Msg", inner).InnerException);
        Assert.Single(new FluentValidation.ValidationException("Msg", [new FluentValidation.Results.ValidationFailure("P", "M")]).Errors);
    }
}
