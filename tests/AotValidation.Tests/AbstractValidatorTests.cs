#pragma warning disable CA1859, MA0048 // Interface-typed locals intentionally test IValidator contracts; fixtures colocated with test class.
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

internal class PersonModel
{
    public string? Forename { get; set; }

    public string? Surname { get; set; }
}

internal sealed class DerivedPersonModel : PersonModel
{
    public string? Nickname { get; set; }
}

internal sealed class UnrelatedAddressModel
{
    public string? Line1 { get; set; }
}

internal sealed class PersonModelValidator : AbstractValidator<PersonModel>
{
    public PersonModelValidator()
    {
        RuleFor(x => x.Forename).NotNull();
    }
}

internal sealed class UninterceptedPersonValidator : AbstractValidator<PersonModel>
{
}

internal sealed class BridgePersonModelValidator : FluentValidation.AbstractValidator<PersonModel>
{
    public BridgePersonModelValidator()
    {
        RuleFor(x => x.Forename).NotNull();
    }
}

public sealed class AbstractValidatorTests
{
    [Fact]
    public void When_the_validators_pass_then_Validate_returns_valid_result()
    {
        var validator = new PersonModelValidator();

        var result = validator.Validate(new PersonModel { Forename = "Jeremy" });

        Assert.True(result.IsValid);
        Assert.Same(ValidationResult.Valid, result);
    }

    [Fact]
    public void When_the_validators_fail_then_Validate_returns_invalid_result()
    {
        var validator = new PersonModelValidator();

        var result = validator.Validate(new PersonModel());

        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_the_validators_fail_then_errors_are_accessible_via_Errors_property()
    {
        var validator = new PersonModelValidator();

        var result = validator.Validate(new PersonModel());

        Assert.Single(result.Errors);
        Assert.Equal("Forename", result.Errors[0].PropertyName);
        Assert.Equal("'Forename' must not be empty.", result.Errors[0].ErrorMessage);
    }

    [Fact]
    public void Should_not_maintain_state_across_calls()
    {
        var validator = new PersonModelValidator();

        _ = validator.Validate(new PersonModel());
        var second = validator.Validate(new PersonModel());

        Assert.Single(second.Errors);
    }

    [Fact]
    public void Should_throw_when_RuleFor_expression_is_null()
    {
        var validator = new PersonModelValidator();

        Assert.Throws<ArgumentNullException>(() => validator.RuleFor<string?>(null!));
    }

    [Fact]
    public void Should_throw_when_instance_is_null()
    {
        var validator = new PersonModelValidator();

        Assert.Throws<ArgumentNullException>(() => validator.Validate(null!));
    }

    [Fact]
    public void Unintercepted_Validate_throws_InvalidOperationException_and_checks_null()
    {
#pragma warning disable AOTV001 // Intentionally testing un-intercepted base AbstractValidator<T>.Validate behavior.
        AbstractValidator<PersonModel> validator = new UninterceptedPersonValidator();

        Assert.Throws<ArgumentNullException>(() => validator.Validate(null!));
        var ex = Assert.Throws<InvalidOperationException>(() => validator.Validate(new PersonModel()));
        Assert.Contains("AotValidation.Generator", ex.Message, StringComparison.Ordinal);
#pragma warning restore AOTV001
    }

    [Fact]
    public void CanValidateInstancesOfType_returns_true_when_comparing_against_same_type()
    {
        IValidator validator = new PersonModelValidator();

        Assert.True(validator.CanValidateInstancesOfType(typeof(PersonModel)));
    }

    [Fact]
    public void CanValidateInstancesOfType_returns_true_when_comparing_against_subclass()
    {
        IValidator validator = new PersonModelValidator();

        Assert.True(validator.CanValidateInstancesOfType(new DerivedPersonModel { Nickname = "Der" }.GetType()));
    }

    [Fact]
    public void CanValidateInstancesOfType_returns_false_when_comparing_against_some_other_type()
    {
        IValidator validator = new PersonModelValidator();

        Assert.False(validator.CanValidateInstancesOfType(new UnrelatedAddressModel { Line1 = "Main" }.GetType()));
    }

    [Fact]
    public void CanValidateInstancesOfType_throws_ArgumentNullException_when_type_is_null()
    {
        IValidator validator = new PersonModelValidator();

        Assert.Throws<ArgumentNullException>(() => validator.CanValidateInstancesOfType(null!));
    }

    [Fact]
    public void IValidator_IsContravariant_ForDerivedTypes()
    {
        IValidator<DerivedPersonModel> validator = new PersonModelValidator();

        Assert.True(validator.CanValidateInstancesOfType(typeof(DerivedPersonModel)));
        Assert.True(validator.CanValidateInstancesOfType(typeof(PersonModel)));
        Assert.False(validator.CanValidateInstancesOfType(typeof(UnrelatedAddressModel)));
    }

    [Fact]
    public void Severity_EnumValues_MatchFluentValidation()
    {
        Assert.Equal(0, (int)Severity.Error);
        Assert.Equal(1, (int)Severity.Warning);
        Assert.Equal(2, (int)Severity.Info);
    }

    [Fact]
    public void Bridge_AbstractValidator_MatchesCoreContracts()
    {
        var validator = new BridgePersonModelValidator();
        FluentValidation.IValidator nonGeneric = validator;

        Assert.True(nonGeneric.CanValidateInstancesOfType(typeof(PersonModel)));
        Assert.True(nonGeneric.CanValidateInstancesOfType(typeof(DerivedPersonModel)));
        Assert.False(nonGeneric.CanValidateInstancesOfType(typeof(UnrelatedAddressModel)));
        Assert.Throws<ArgumentNullException>(() => nonGeneric.CanValidateInstancesOfType(null!));
        Assert.Throws<ArgumentNullException>(() => validator.RuleFor<string?>(null!));

        var valid = validator.Validate(new PersonModel { Forename = "Ada" });
        Assert.True(valid.IsValid);
        Assert.Same(FluentValidation.Results.ValidationResult.Valid, valid);

        var invalid = validator.Validate(new PersonModel());
        Assert.False(invalid.IsValid);
        Assert.Single(invalid.Errors);
    }
}
