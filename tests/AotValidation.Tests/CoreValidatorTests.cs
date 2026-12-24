#pragma warning disable MA0048 // Test fixtures colocated with test class.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class Customer
{
    public string? Name { get; set; }

    public string? Code { get; set; }
}

internal sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(c => c.Name).NotNull().NotEmpty().MinimumLength(2).MaximumLength(50);
        RuleFor(c => c.Code).NotEmpty();
    }
}

internal sealed class BridgeCustomerValidator : FluentValidation.AbstractValidator<Customer>
{
    public BridgeCustomerValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MinimumLength(3);
    }
}

public sealed class CoreValidatorTests
{
    [Fact]
    public void Validate_ValidCustomer_ReturnsSharedValidResult()
    {
        var validator = new CustomerValidator();
        var customer = new Customer { Name = "Alice", Code = "C001" };

        var result = validator.Validate(customer);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Validate_InvalidCustomer_ReturnsExpectedErrors()
    {
        var validator = new CustomerValidator();
        var customer = new Customer { Name = "A", Code = "   " };

        var result = validator.Validate(customer);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Name", result.Errors[0].PropertyName);
        Assert.Equal("Code", result.Errors[1].PropertyName);
    }

    [Fact]
    public void Validate_HappyPath_AllocatesZeroBytes()
    {
        var validator = new CustomerValidator();
        var customer = new Customer { Name = "Alice", Code = "C001" };

        // Warm up JIT
        _ = validator.Validate(customer);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(customer);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void BridgeValidator_ValidAndInvalid_WorkViaInterceptor()
    {
        var validator = new BridgeCustomerValidator();

        var valid = validator.Validate(new Customer { Name = "Alice" });
        Assert.True(valid.IsValid);
        Assert.Same(FluentValidation.Results.ValidationResult.Valid, valid);

        var invalid = validator.Validate(new Customer { Name = "A" });
        Assert.False(invalid.IsValid);
        Assert.Single(invalid.Errors);
        Assert.Equal("Name", invalid.Errors[0].PropertyName);
    }
}
