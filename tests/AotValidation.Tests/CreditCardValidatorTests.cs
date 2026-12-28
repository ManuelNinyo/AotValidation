#pragma warning disable MA0048 // Test fixtures colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class CreditCardPerson
{
    public string? CreditCard { get; set; }
}

internal sealed class CreditCardPersonValidator : AbstractValidator<CreditCardPerson>
{
    public CreditCardPersonValidator()
    {
        RuleFor(x => x.CreditCard).CreditCard();
    }
}

public sealed class CreditCardValidatorTests
{
    private readonly CreditCardPersonValidator _validator = new();

    [Fact]
    public void IsValidTests()
    {
        Assert.True(_validator.Validate(new CreditCardPerson { CreditCard = null }).IsValid);
        Assert.True(_validator.Validate(new CreditCardPerson { CreditCard = "0000000000000000" }).IsValid);
        Assert.True(_validator.Validate(new CreditCardPerson { CreditCard = "1234567890123452" }).IsValid);
        Assert.True(_validator.Validate(new CreditCardPerson { CreditCard = "1234-5678-9012-3452" }).IsValid);
        Assert.True(_validator.Validate(new CreditCardPerson { CreditCard = "1234 5678 9012 3452" }).IsValid);
        Assert.False(_validator.Validate(new CreditCardPerson { CreditCard = "0000000000000001" }).IsValid);
    }

    [Fact]
    public void When_validation_fails_the_default_error_should_be_set()
    {
        var result = _validator.Validate(new CreditCardPerson { CreditCard = "foo" });

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal("'Credit Card' is not a valid credit card number.", error.ErrorMessage);
        Assert.Equal("CreditCardValidator", error.ErrorCode);
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var person = new CreditCardPerson { CreditCard = "1234-5678-9012-3452" };

        // Warm up JIT.
        Assert.True(_validator.Validate(person).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = _validator.Validate(person);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(result.IsValid);
        Assert.Equal(0, after - before);
    }
}
