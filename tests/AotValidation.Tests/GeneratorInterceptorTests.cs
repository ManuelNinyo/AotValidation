#pragma warning disable MA0048 // Test fixtures colocated with test class.
using AotValidation;
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

internal sealed class Widget
{
    public string? Name { get; set; }

    public string? @event { get; set; }
}

internal sealed class WidgetValidator : AbstractValidator<Widget>
{
    private const int MinNameLength = 3;

    public WidgetValidator()
    {
        RuleFor((Widget w) => w.Name).NotNull().NotEmpty().MinimumLength(MinNameLength).MaximumLength(20);
        RuleFor(w => w.@event).NotEmpty();
    }
}

internal sealed class ExpressionCtorWidgetValidator : AbstractValidator<Widget>
{
    public ExpressionCtorWidgetValidator() => RuleFor(w => w.Name).NotEmpty();
}

internal sealed class EmptyWidgetValidator : AbstractValidator<Widget>
{
}

internal sealed class OverridingWidgetValidator : AbstractValidator<Widget>
{
    public override ValidationResult Validate(Widget instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        return new ValidationResult([new ValidationFailure("Custom", "From override", instance.Name)]);
    }
}

internal sealed class CustomThrowWidgetValidator : AbstractValidator<Widget>
{
    public CustomThrowWidgetValidator() => RuleFor(w => w.Name).NotEmpty();

    public override void ValidateAndThrow(Widget instance) =>
        throw new InvalidOperationException("Custom ValidateAndThrow override");
}

public sealed class GeneratorInterceptorTests
{
    [Fact]
    public void ValidateAndThrow_ValidWidget_DoesNotThrowAndAllocatesZeroBytes()
    {
        var validator = new WidgetValidator();
        var widget = new Widget { Name = "Sprocket", @event = "Created" };

        // Warm up JIT
        validator.ValidateAndThrow(widget);

        var before = GC.GetAllocatedBytesForCurrentThread();
        validator.ValidateAndThrow(widget);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ValidateAndThrow_InvalidWidget_ThrowsValidationExceptionWithFailures()
    {
        var validator = new WidgetValidator();
        var widget = new Widget { Name = "A", @event = "  " };

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(widget));

        var errors = ex.Errors.ToList();
        Assert.Equal(2, errors.Count);
        Assert.Equal("Name", errors[0].PropertyName);
        Assert.Equal("event", errors[1].PropertyName);
    }

    [Fact]
    public void Validate_HappyPathWithKeywordPropertyAndConstArg_AllocatesZeroBytes()
    {
        var validator = new WidgetValidator();
        var widget = new Widget { Name = "Sprocket", @event = "Created" };

        // Warm up JIT
        _ = validator.Validate(widget);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(widget);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Same(ValidationResult.Valid, result);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Validate_ExpressionBodiedConstructorValidator_InterceptsCorrectly()
    {
        var validator = new ExpressionCtorWidgetValidator();

        Assert.True(validator.Validate(new Widget { Name = "Gear" }).IsValid);

        var invalid = validator.Validate(new Widget { Name = string.Empty });
        Assert.False(invalid.IsValid);
        Assert.Single(invalid.Errors);
    }

    [Fact]
    public void Validate_EmptyValidator_ReturnsSharedValidResultAndAllocatesZeroBytes()
    {
        var validator = new EmptyWidgetValidator();
        var widget = new Widget();

        // Warm up JIT
        _ = validator.Validate(widget);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(widget);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Same(ValidationResult.Valid, result);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ExplicitValidateOverride_ExecutesUserOverrideForValidateAndValidateAndThrow()
    {
        var validator = new OverridingWidgetValidator();
        var widget = new Widget { Name = "Valid" };

        var result = validator.Validate(widget);
        Assert.False(result.IsValid);
        var failure = Assert.Single(result.Errors);
        Assert.Equal("Custom", failure.PropertyName);
        Assert.Equal("From override", failure.ErrorMessage);

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(widget));
        var exFailure = Assert.Single(ex.Errors);
        Assert.Equal("From override", exFailure.ErrorMessage);
    }

    [Fact]
    public void ExplicitValidateAndThrowOverride_ExecutesUserOverrideWhileValidateStillIntercepts()
    {
        var validator = new CustomThrowWidgetValidator();
        var widget = new Widget { Name = "Sprocket" };

        var valid = validator.Validate(widget);
        Assert.True(valid.IsValid);
        Assert.Same(ValidationResult.Valid, valid);

        var ex = Assert.Throws<InvalidOperationException>(() => validator.ValidateAndThrow(widget));
        Assert.Equal("Custom ValidateAndThrow override", ex.Message);
    }
}
