#pragma warning disable MA0048 // Test file contains test model and validator types.
using System.Text.Json;
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

internal enum CrossFeaturePaymentTier
{
    None = 0,
    Standard = 1,
    Premium = 2,
}

internal sealed class CrossFeatureCheckoutModel
{
    public string? Email { get; set; }

    public string? PromoCode { get; set; }

    public decimal Amount { get; set; }

    public CrossFeaturePaymentTier Tier { get; set; }

    public string? TierName { get; set; }

    public string? Notes { get; set; }
}

internal sealed class CrossFeatureCheckoutValidator : AbstractValidator<CrossFeatureCheckoutModel>
{
    public CrossFeatureCheckoutValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email required")
            .EmailAddress()
                .WithMessage("{PropertyName} '{PropertyValue}' is invalid")
                .WithErrorCode("E_EMAIL")
                .WithSeverity(Severity.Warning)
                .WithState(static _ => "email-state")
            .WithName("Contact Email")
            .DependentRules(() =>
            {
                RuleFor(x => x.PromoCode)
                    .Matches(@"^[A-Z]{3}-\d{2}$")
                    .WithMessage("Promo {PropertyValue} must match {RegularExpression}");
            });

        RuleFor(x => x.Amount)
            .PrecisionScale(5, 2, ignoreTrailingZeros: true)
            .WithMessage("Amount exceeds {ExpectedPrecision}/{ExpectedScale} ({Digits} digits)");

        RuleFor(x => x.Tier)
            .IsInEnum()
            .WithErrorCode("E_TIER");

        RuleFor(x => x.TierName)
            .IsEnumName(typeof(CrossFeaturePaymentTier), caseSensitive: false)
            .Must(static name => name is null || !string.Equals(name, "Blocked", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Tier name rejected");

        RuleFor(x => x.Notes)
            .Custom((notes, ctx) =>
            {
                if (notes is not null && notes.Contains("FORBIDDEN", StringComparison.Ordinal))
                {
                    ctx.AddFailure("Notes contain forbidden token.");
                }
            });
    }
}

public sealed class CrossFeatureIntegrationTests
{
    [Fact]
    public void CrossFeature_ValidModel_AllocatesZeroBytes()
    {
        var validator = new CrossFeatureCheckoutValidator();
        var model = new CrossFeatureCheckoutModel
        {
            Email = "user@example.com",
            PromoCode = "VIP-42",
            Amount = 123.45m,
            Tier = CrossFeaturePaymentTier.Premium,
            TierName = "standard",
            Notes = "All good",
        };

        // Warmup
        Assert.True(validator.Validate(model).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(model);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(result.IsValid);
        Assert.Equal(0, after - before);
    }

    [Fact]
    public void CrossFeature_CascadeStopAndDependentRules_SkipDependentOnParentFailure()
    {
        var validator = new CrossFeatureCheckoutValidator();
        var model = new CrossFeatureCheckoutModel
        {
            Email = "not-an-email",
            PromoCode = "bad",
            Amount = 1234.56m,
            Tier = (CrossFeaturePaymentTier)99,
            TierName = "InvalidTier",
            Notes = "contains FORBIDDEN word",
        };

        var result = validator.Validate(model);

        Assert.False(result.IsValid);
        Assert.DoesNotContain(result.Errors, static e => string.Equals(e.PropertyName, "PromoCode", StringComparison.Ordinal));

        var emailError = Assert.Single(result.Errors, static e => string.Equals(e.PropertyName, "Email", StringComparison.Ordinal));
        Assert.Equal("Contact Email 'not-an-email' is invalid", emailError.ErrorMessage);
        Assert.Equal("E_EMAIL", emailError.ErrorCode);
        Assert.Equal(Severity.Warning, emailError.Severity);
        Assert.Equal("email-state", emailError.CustomState);

        var amountError = Assert.Single(result.Errors, static e => string.Equals(e.PropertyName, "Amount", StringComparison.Ordinal));
        Assert.Equal("Amount exceeds 5/2 (6 digits)", amountError.ErrorMessage);

        var tierError = Assert.Single(result.Errors, static e => string.Equals(e.PropertyName, "Tier", StringComparison.Ordinal));
        Assert.Equal("E_TIER", tierError.ErrorCode);

        Assert.Contains(result.Errors, static e => string.Equals(e.PropertyName, "TierName", StringComparison.Ordinal));
        Assert.Contains(result.Errors, static e =>
            string.Equals(e.PropertyName, "Notes", StringComparison.Ordinal) &&
            string.Equals(e.ErrorMessage, "Notes contain forbidden token.", StringComparison.Ordinal));

        // Round-trip through AOT-safe System.Text.Json context
        var json = JsonSerializer.Serialize(result, AotValidationJsonSerializerContext.Default.ValidationResult);
        var deserialized = JsonSerializer.Deserialize(json, AotValidationJsonSerializerContext.Default.ValidationResult);
        Assert.NotNull(deserialized);
        Assert.Equal(result.Errors.Count, deserialized.Errors.Count);
        Assert.Equal("E_EMAIL", deserialized.Errors[0].ErrorCode);
        Assert.Equal(Severity.Warning, deserialized.Errors[0].Severity);
    }

    [Fact]
    public void CrossFeature_ParentPasses_DependentMatchesRunsWithRegexPlaceholder()
    {
        var validator = new CrossFeatureCheckoutValidator();
        var model = new CrossFeatureCheckoutModel
        {
            Email = "ok@example.com",
            PromoCode = "invalid",
            Amount = 10.50m,
            Tier = CrossFeaturePaymentTier.Standard,
            TierName = "Premium",
            Notes = null,
        };

        var result = validator.Validate(model);

        Assert.False(result.IsValid);
        var promoError = Assert.Single(result.Errors);
        Assert.Equal("PromoCode", promoError.PropertyName);
        Assert.Equal(@"Promo invalid must match ^[A-Z]{3}-\d{2}$", promoError.ErrorMessage);
        Assert.NotNull(promoError.FormattedMessagePlaceholderValues);
        Assert.Equal(@"^[A-Z]{3}-\d{2}$", promoError.FormattedMessagePlaceholderValues["RegularExpression"]);
    }
}
