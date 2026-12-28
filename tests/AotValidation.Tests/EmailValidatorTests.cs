#pragma warning disable MA0048, CS0618 // Test fixtures colocated with test class; Net4xRegex intentionally tested for parity.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class EmailPerson
{
    public string? Email { get; set; }
}

internal sealed class LegacyRegexEmailValidator : AbstractValidator<EmailPerson>
{
    public LegacyRegexEmailValidator()
    {
        RuleFor(x => x.Email).EmailAddress(EmailValidationMode.Net4xRegex);
    }
}

internal sealed class AspNetCoreEmailValidator : AbstractValidator<EmailPerson>
{
    public AspNetCoreEmailValidator()
    {
        RuleFor(x => x.Email).EmailAddress(EmailValidationMode.AspNetCoreCompatible);
    }
}

internal sealed class DefaultEmailValidator : AbstractValidator<EmailPerson>
{
    public DefaultEmailValidator()
    {
        RuleFor(x => x.Email).EmailAddress();
    }
}

public sealed class EmailValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("testperso")]
    [InlineData("first.last@test..co.uk")]
    [InlineData("thisisaverylongstringcodeplex.com")]
    public void Invalid_email_addresses_regex(string email)
    {
        var validator = new LegacyRegexEmailValidator();
        var result = validator.Validate(new EmailPerson { Email = email });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("'Email' is not a valid email address.", error.ErrorMessage);
        Assert.Equal("EmailValidator", error.ErrorCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("testperson@gmail.com")]
    [InlineData("TestPerson@gmail.com")]
    [InlineData("testperson+label@gmail.com")]
    [InlineData("\"Abc\\@def\"@example.com")]
    [InlineData("\"Fred Bloggs\"@example.com")]
    [InlineData("\"Joe\\Blow\"@example.com")]
    [InlineData("\"Abc@def\"@example.com")]
    [InlineData("customer/department=shipping@example.com")]
    [InlineData("$A12345@example.com")]
    [InlineData("!def!xyz%abc@example.com")]
    [InlineData("__somename@example.com")]
    [InlineData("first.last@test.co.uk")]
    public void Valid_email_addresses_regex(string? email)
    {
        var validator = new LegacyRegexEmailValidator();
        var result = validator.Validate(new EmailPerson { Email = email });

        Assert.True(result.IsValid, $"The email address {email} should be valid");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1234@someDomain.com")]
    [InlineData("firstName.lastName@someDomain.com")]
    [InlineData("\u00A0@someDomain.com")]
    [InlineData("!#$%&'*+-/=?^_`|~@someDomain.com")]
    [InlineData("\"firstName.lastName\"@someDomain.com")]
    [InlineData("someName@someDomain.com")]
    [InlineData("someName@some~domain.com")]
    [InlineData("someName@some_domain.com")]
    [InlineData("someName@1234.com")]
    [InlineData("someName@someDomain\uFFEF.com")]
    public void Valid_email_addresses_aspnetcore_compatible(string? email)
    {
        var explicitValidator = new AspNetCoreEmailValidator();
        var defaultValidator = new DefaultEmailValidator();
        var person = new EmailPerson { Email = email };

        Assert.True(explicitValidator.Validate(person).IsValid);
        Assert.True(defaultValidator.Validate(person).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \r \t \n")]
    [InlineData("@someDomain.com")]
    [InlineData("@someDomain@abc.com")]
    [InlineData("someName")]
    [InlineData("someName@")]
    [InlineData("someName@a@b.com")]
    public void Fails_email_validation_aspnetcore_compatible(string email)
    {
        var explicitValidator = new AspNetCoreEmailValidator();
        var defaultValidator = new DefaultEmailValidator();
        var person = new EmailPerson { Email = email };

        var explicitResult = explicitValidator.Validate(person);
        var defaultResult = defaultValidator.Validate(person);

        Assert.False(explicitResult.IsValid);
        Assert.Equal("'Email' is not a valid email address.", Assert.Single(explicitResult.Errors).ErrorMessage);
        Assert.False(defaultResult.IsValid);
        Assert.Equal("'Email' is not a valid email address.", Assert.Single(defaultResult.Errors).ErrorMessage);
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var aspNetValidator = new AspNetCoreEmailValidator();
        var net4xValidator = new LegacyRegexEmailValidator();
        var person = new EmailPerson { Email = "first.last@example.com" };

        // Warm up JIT and static regex state.
        Assert.True(aspNetValidator.Validate(person).IsValid);
        Assert.True(net4xValidator.Validate(person).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = aspNetValidator.Validate(person);
        var r2 = net4xValidator.Validate(person);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.Equal(0, after - before);
    }
}
