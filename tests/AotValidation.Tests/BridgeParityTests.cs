#pragma warning disable MA0048 // Drop-in bridge test fixtures colocated with test class.
using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Results;
using FluentValidation.Validators;
using Xunit;

namespace FluentValidation.BridgeTests;

internal enum OrderStatus
{
    Pending = 0,
    Paid = 1,
    Shipped = 2,
}

internal sealed class BridgeOrder
{
    public string? Reference { get; set; }

    public string? Email { get; set; }

    public int Quantity { get; set; }

    public decimal Total { get; set; }

    public OrderStatus Status { get; set; }

    public string? StatusName { get; set; }
}

internal sealed class PureDropInOrderValidator : AbstractValidator<BridgeOrder>
{
    public PureDropInOrderValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Continue;
        RuleLevelCascadeMode = CascadeMode.Continue;

        RuleFor(x => x.Reference).NotNull().NotEmpty().MinimumLength(3).MaximumLength(20);
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(100);
        RuleFor(x => x.Total).InclusiveBetween(0.01m, 10000m);
    }
}

public sealed class BridgeParityTests
{
    [Fact]
    public void DropIn_Validator_without_AotValidation_using_validates_and_allocates_zero_bytes_on_happy_path()
    {
        var validator = new PureDropInOrderValidator();
        var validOrder = new BridgeOrder { Reference = "ORD-100", Quantity = 5, Total = 99.50m };

        // Warm up JIT
        _ = validator.Validate(validOrder);

        var before = GC.GetAllocatedBytesForCurrentThread();
        ValidationResult validResult = validator.Validate(validOrder);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(validResult.IsValid);
        Assert.Same(ValidationResult.Valid, validResult);
        Assert.Equal(0, allocated);

        var invalidOrder = new BridgeOrder { Reference = "A", Quantity = 0, Total = 0m };
        ValidationResult invalidResult = validator.Validate(invalidOrder);

        Assert.False(invalidResult.IsValid);
        Assert.Equal(3, invalidResult.Errors.Count);
        Assert.Equal("Reference", invalidResult.Errors[0].PropertyName);
        Assert.Equal("Quantity", invalidResult.Errors[1].PropertyName);
        Assert.Equal("Total", invalidResult.Errors[2].PropertyName);
    }

    [Fact]
    public void DropIn_Validator_ValidateAndThrow_throws_bridge_ValidationException()
    {
        var validator = new PureDropInOrderValidator();
        var invalidOrder = new BridgeOrder { Reference = string.Empty, Quantity = -1, Total = 10m };

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(invalidOrder));
        Assert.NotEmpty(ex.Errors);
        Assert.All(ex.Errors, static e => Assert.IsType<ValidationFailure>(e));
    }

    [Fact]
    public void DropIn_IValidator_CanValidateInstancesOfType_works()
    {
        var validator = new PureDropInOrderValidator();

        Assert.IsAssignableFrom<IValidator>(validator);
        Assert.IsAssignableFrom<IValidator<BridgeOrder>>(validator);
        Assert.True(validator.CanValidateInstancesOfType(typeof(BridgeOrder)));
        Assert.False(validator.CanValidateInstancesOfType(typeof(string)));
    }

    [Fact]
    public void DropIn_CascadeMode_Severity_and_ValidatorOptions_match_FluentValidation_12()
    {
        Assert.Equal(0, (int)CascadeMode.Continue);
        Assert.Equal(2, (int)CascadeMode.Stop);
        Assert.Equal(0, (int)Severity.Error);
        Assert.Equal(1, (int)Severity.Warning);
        Assert.Equal(2, (int)Severity.Info);

        var validator = new PureDropInOrderValidator();
        Assert.Equal(CascadeMode.Continue, validator.ClassLevelCascadeMode);
        Assert.Equal(CascadeMode.Continue, validator.RuleLevelCascadeMode);

        Assert.Equal(CascadeMode.Continue, ValidatorOptions.Global.DefaultClassLevelCascadeMode);
        Assert.Equal(CascadeMode.Continue, ValidatorOptions.Global.DefaultRuleLevelCascadeMode);
        Assert.Equal(Severity.Error, ValidatorOptions.Global.Severity);
    }

    [Fact]
    public void DropIn_ValidationContext_records_failures_and_context_data()
    {
        var order = new BridgeOrder { Reference = "ORD-1" };
        var context = new ValidationContext<BridgeOrder>(order);

        Assert.Same(order, context.InstanceToValidate);
        context.RootContextData["Tenant"] = "acme";
        Assert.Equal("acme", context.RootContextData["Tenant"]);

        context.AddFailure("General error");
        context.AddFailure("Reference", "Bad reference");
        context.AddFailure(new ValidationFailure("Total", "Too high") { Severity = Severity.Warning });

        Assert.Throws<ArgumentNullException>(() => context.AddFailure((string)null!));
        Assert.Throws<ArgumentNullException>(() => context.AddFailure((ValidationFailure)null!));
    }

    [Fact]
    public void DropIn_Milestone2_rule_and_option_builder_signatures_are_available()
    {
        var method = typeof(SignatureCheckValidator).GetMethod(nameof(SignatureCheckValidator.DefineRules));
        Assert.NotNull(method);
    }

    private abstract class SignatureCheckValidator : AbstractValidator<BridgeOrder>
    {
        public void DefineRules()
        {
            RuleFor(x => x.Email)
                .Cascade(CascadeMode.Stop)
                .EmailAddress(EmailValidationMode.AspNetCoreCompatible)
                .CreditCard()
                .Matches("^[a-z]+$", RegexOptions.IgnoreCase)
                .WithMessage("Invalid email")
                .WithErrorCode("E001")
                .WithName("Email Address")
                .OverridePropertyName("ContactEmail")
                .WithSeverity(Severity.Warning)
                .WithState(static o => o.Reference)
                .OnFailure(static (_, _) => { })
                .DependentRules(static () => { });

            RuleFor(x => x.Total)
                .PrecisionScale(10, 2, ignoreTrailingZeros: true)
                .Must(static v => v >= 0m)
                .Custom(static (value, ctx) =>
                {
                    if (value < 0m)
                    {
                        ctx.AddFailure("Negative total");
                    }
                });

            RuleFor(x => x.Status).IsInEnum();
            RuleFor(x => x.StatusName).IsEnumName(typeof(OrderStatus), caseSensitive: false);
        }
    }
}
