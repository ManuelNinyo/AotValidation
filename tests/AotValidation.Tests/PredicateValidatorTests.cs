#pragma warning disable MA0006, MA0048 // Test fixtures colocated with test class; == operator mirrors reference PredicateValidatorTester.cs.
using System.Globalization;
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal sealed class PredicatePerson
{
    public string? Forename { get; set; }

    public string? Surname { get; set; }

    public int Age { get; set; }

    public List<int>? Scores { get; set; }
}

internal static class PredicateHelpers
{
    public static bool IsJeremy(string? value) => string.Equals(value, "Jeremy", StringComparison.Ordinal);

    public static bool DiffersFromSurname(PredicatePerson person, string? forename)
        => !string.Equals(person.Surname, forename, StringComparison.Ordinal);

    public static bool CheckWithContext(PredicatePerson person, string? forename, ValidationContext<PredicatePerson> context)
        => ReferenceEquals(context.InstanceToValidate, person) && !string.IsNullOrEmpty(forename);
}

internal sealed class BasicPredicateValidator : AbstractValidator<PredicatePerson>
{
    public BasicPredicateValidator()
    {
        RuleFor(x => x.Forename).Must(forename => forename == "Jeremy");
    }
}

internal sealed class TwoParamPredicateValidator : AbstractValidator<PredicatePerson>
{
    public TwoParamPredicateValidator()
    {
        RuleFor(x => x.Forename).Must((person, forename) => forename != person.Surname);
    }
}

internal sealed class ThreeParamPredicateValidator : AbstractValidator<PredicatePerson>
{
    public ThreeParamPredicateValidator()
    {
        RuleFor(x => x.Forename).Must((person, forename, ctx) =>
            ReferenceEquals(ctx.InstanceToValidate, person) && forename == "Jeremy");
    }
}

internal sealed class BlockBodyPredicateValidator : AbstractValidator<PredicatePerson>
{
    public BlockBodyPredicateValidator()
    {
        RuleFor(x => x.Forename).Must(forename =>
        {
            if (string.IsNullOrWhiteSpace(forename))
            {
                return false;
            }

            var trimmed = forename.Trim();
            return trimmed.Length >= 3;
        });
    }
}

internal sealed class StaticMethodGroupPredicateValidator : AbstractValidator<PredicatePerson>
{
    public StaticMethodGroupPredicateValidator()
    {
        RuleFor(x => x.Forename)
            .Must(PredicateHelpers.IsJeremy)
            .Must(PredicateHelpers.DiffersFromSurname)
            .Must(PredicateHelpers.CheckWithContext);
    }
}

internal sealed class ValueTypeAndLinqPredicateValidator : AbstractValidator<PredicatePerson>
{
    public ValueTypeAndLinqPredicateValidator()
    {
        RuleFor(x => x.Age).Must(static age => age >= 18 && age <= 120);
        RuleFor(x => x.Scores).Must(scores => scores is null || scores.All(static s => s >= 0));
    }
}

internal sealed class ChainedPredicateValidator : AbstractValidator<PredicatePerson>
{
    public ChainedPredicateValidator()
    {
        RuleFor(x => x.Forename)
            .NotNull()
            .Must(static name => name is null || name.StartsWith('J'));
    }
}

internal sealed class BridgePredicateValidator : FluentValidation.AbstractValidator<PredicatePerson>
{
    public BridgePredicateValidator()
    {
        RuleFor(x => x.Forename).Must(forename => forename == "Jeremy");
    }
}

public sealed class PredicateValidatorTests
{
    [Fact]
    public void Should_fail_when_predicate_returns_false()
    {
        var validator = new BasicPredicateValidator();
        var result = validator.Validate(new PredicatePerson { Forename = "Foo" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_succeed_when_predicate_returns_true()
    {
        var validator = new BasicPredicateValidator();
        var result = validator.Validate(new PredicatePerson { Forename = "Jeremy" });

        Assert.True(result.IsValid);
        Assert.Same(AotValidation.Results.ValidationResult.Valid, result);
    }

    [Fact]
    public void Should_throw_when_predicate_is_null()
    {
        var builder = new DummyRuleBuilder<PredicatePerson, string?>();

        Assert.Throws<ArgumentNullException>(() => builder.Must((Func<string?, bool>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.Must((Func<PredicatePerson, string?, bool>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.Must((Func<PredicatePerson, string?, ValidationContext<PredicatePerson>, bool>)null!));
    }

    [Fact]
    public void When_validation_fails_the_default_error_should_be_set()
    {
        var validator = new BasicPredicateValidator();
        var result = validator.Validate(new PredicatePerson { Forename = "Foo" });

        Assert.Equal("The specified condition was not met for 'Forename'.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void When_validation_fails_metadata_should_be_set_on_failure()
    {
        var validator = new BasicPredicateValidator();
        var result = validator.Validate(new PredicatePerson { Forename = "test" });
        var error = Assert.Single(result.Errors);

        Assert.NotNull(error);
        Assert.Equal("Forename", error.PropertyName);
        Assert.Equal("test", error.AttemptedValue);
        Assert.Equal("PredicateValidator", error.ErrorCode);

        Assert.NotNull(error.FormattedMessagePlaceholderValues);
        Assert.Equal(3, error.FormattedMessagePlaceholderValues.Count);
        Assert.True(error.FormattedMessagePlaceholderValues.ContainsKey("PropertyName"));
        Assert.True(error.FormattedMessagePlaceholderValues.ContainsKey("PropertyValue"));
        Assert.True(error.FormattedMessagePlaceholderValues.ContainsKey("PropertyPath"));

        Assert.Equal("Forename", error.FormattedMessagePlaceholderValues["PropertyName"]);
        Assert.Equal("test", error.FormattedMessagePlaceholderValues["PropertyValue"]);
        Assert.Equal("Forename", error.FormattedMessagePlaceholderValues["PropertyPath"]);
    }

    [Fact]
    public void Two_parameter_predicate_receives_instance_and_property_value()
    {
        var validator = new TwoParamPredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Forename = "Jeremy", Surname = "Skinner" }).IsValid);
        Assert.False(validator.Validate(new PredicatePerson { Forename = "Jeremy", Surname = "Jeremy" }).IsValid);
    }

    [Fact]
    public void Three_parameter_predicate_receives_validation_context()
    {
        var validator = new ThreeParamPredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Forename = "Jeremy" }).IsValid);
        Assert.False(validator.Validate(new PredicatePerson { Forename = "Other" }).IsValid);
    }

    [Fact]
    public void Block_bodied_predicate_evaluates_correctly()
    {
        var validator = new BlockBodyPredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Forename = "  Bob  " }).IsValid);
        Assert.False(validator.Validate(new PredicatePerson { Forename = "  Bo  " }).IsValid);
        Assert.False(validator.Validate(new PredicatePerson { Forename = null }).IsValid);
    }

    [Fact]
    public void Static_method_groups_work_for_all_arities()
    {
        var validator = new StaticMethodGroupPredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Forename = "Jeremy", Surname = "Skinner" }).IsValid);

        var invalid = validator.Validate(new PredicatePerson { Forename = "Jeremy", Surname = "Jeremy" });
        Assert.False(invalid.IsValid);
        Assert.Single(invalid.Errors);
    }

    [Fact]
    public void Value_type_and_extension_method_predicates_work()
    {
        var validator = new ValueTypeAndLinqPredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Age = 30, Scores = [10, 20] }).IsValid);

        var invalid = validator.Validate(new PredicatePerson { Age = 10, Scores = [10, -1] });
        Assert.False(invalid.IsValid);
        Assert.Equal(2, invalid.Errors.Count);
    }

    [Fact]
    public void Chained_rules_with_must_evaluate_together()
    {
        var validator = new ChainedPredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Forename = "Jeremy" }).IsValid);
        Assert.Single(validator.Validate(new PredicatePerson { Forename = null }).Errors);
        Assert.Single(validator.Validate(new PredicatePerson { Forename = "Alice" }).Errors);
    }

    [Fact]
    public void Bridge_validator_must_works_via_interceptor()
    {
        var validator = new BridgePredicateValidator();

        Assert.True(validator.Validate(new PredicatePerson { Forename = "Jeremy" }).IsValid);

        var invalid = validator.Validate(new PredicatePerson { Forename = "Foo" });
        Assert.False(invalid.IsValid);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Forename", error.PropertyName);
        Assert.Equal("PredicateValidator", error.ErrorCode);
        Assert.Equal("The specified condition was not met for 'Forename'.", error.ErrorMessage);
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var basicValidator = new BasicPredicateValidator();
        var twoParamValidator = new TwoParamPredicateValidator();
        var threeParamValidator = new ThreeParamPredicateValidator();
        var blockValidator = new BlockBodyPredicateValidator();
        var methodGroupValidator = new StaticMethodGroupPredicateValidator();
        var valueTypeValidator = new ValueTypeAndLinqPredicateValidator();

        var person = new PredicatePerson
        {
            Forename = "Jeremy",
            Surname = "Skinner",
            Age = 30,
            Scores = null,
        };

        // Warm up JIT and thread-local context pool
        _ = basicValidator.Validate(person);
        _ = twoParamValidator.Validate(person);
        _ = threeParamValidator.Validate(person);
        _ = blockValidator.Validate(person);
        _ = methodGroupValidator.Validate(person);
        _ = valueTypeValidator.Validate(person);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = basicValidator.Validate(person);
        var r2 = twoParamValidator.Validate(person);
        var r3 = threeParamValidator.Validate(person);
        var r4 = blockValidator.Validate(person);
        var r5 = methodGroupValidator.Validate(person);
        var r6 = valueTypeValidator.Validate(person);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.True(r3.IsValid);
        Assert.True(r4.IsValid);
        Assert.True(r5.IsValid);
        Assert.True(r6.IsValid);
        Assert.Equal(0, allocated);
    }

    private sealed class DummyRuleBuilder<T, TProp> : IRuleBuilder<T, TProp>;
}
