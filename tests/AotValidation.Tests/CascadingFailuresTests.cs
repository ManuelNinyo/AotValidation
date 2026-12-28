using Xunit;

namespace AotValidation.Tests;

[Collection("GlobalValidatorOptions")]
public sealed class CascadingFailuresTests : IDisposable
{
    internal sealed class Person
    {
        public string? Surname { get; set; }
        public string? Forename { get; set; }
        public string? Email { get; set; }
        public string? CreditCard { get; set; }
    }

    private sealed class DefaultCascadeValidator : AbstractValidator<Person>
    {
        public DefaultCascadeValidator()
        {
            RuleFor(x => x.Surname).NotNull().Equal("Foo");
            RuleFor(x => x.Forename).NotNull().Equal("Foo");
            RuleFor(x => x.Email).NotNull().Equal("Foo");
        }
    }

    private sealed class SingleRuleValidator : AbstractValidator<Person>
    {
        public SingleRuleValidator()
        {
            RuleFor(x => x.Surname).NotNull().Equal("Foo");
        }
    }

    private sealed class RuleLevelStopValidator : AbstractValidator<Person>
    {
        public RuleLevelStopValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Surname).NotNull().Equal("Foo").Length(2, 10);
            RuleFor(x => x.Forename).NotNull().Equal("Foo").Length(2, 10);
            RuleFor(x => x.Email).NotNull().Equal("Foo").Length(2, 10);
        }
    }

    private sealed class ClassLevelStopValidator : AbstractValidator<Person>
    {
        public ClassLevelStopValidator()
        {
            ClassLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Surname).NotNull().Equal("Foo");
            RuleFor(x => x.Forename).NotNull().Equal("Foo");
            RuleFor(x => x.Email).NotNull().Equal("Foo");
        }
    }

    private sealed class BothStopValidator : AbstractValidator<Person>
    {
        public BothStopValidator()
        {
            ClassLevelCascadeMode = CascadeMode.Stop;
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Surname).NotNull().Equal("Foo");
            RuleFor(x => x.Forename).NotNull().Equal("Foo");
        }
    }

    private sealed class RuleOverrideContinueValidator : AbstractValidator<Person>
    {
        public RuleOverrideContinueValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Surname).Cascade(CascadeMode.Continue).NotNull().Equal("Foo");
            RuleFor(x => x.Forename).Cascade(CascadeMode.Continue).NotNull().Equal("Foo");
        }
    }

    private sealed class RuleOverrideStopValidator : AbstractValidator<Person>
    {
        public RuleOverrideStopValidator()
        {
            RuleFor(x => x.Surname).Cascade(CascadeMode.Stop).NotNull().Equal("Foo");
        }
    }

    private sealed class SecondValidatorReachedValidator : AbstractValidator<Person>
    {
        public SecondValidatorReachedValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Surname).NotNull().Length(2, 10);
        }
    }

    public CascadingFailuresTests()
    {
        ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Continue;
        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Continue;
    }

    public void Dispose()
    {
        ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Continue;
        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Continue;
    }

    [Fact]
    public void CascadeMode_values_correspond_to_FluentValidation_12()
    {
        Assert.Equal(0, (int)CascadeMode.Continue);
        Assert.Equal(2, (int)CascadeMode.Stop);
    }

    [Fact]
    public void Validation_continues_on_failure_by_default()
    {
        var validator = new SingleRuleValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void Validation_stops_on_first_rule_level_failure_when_global_both_Stop()
    {
        ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Stop;
        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;

        var validator = new SingleRuleValidator();
        var result = validator.Validate(new Person());
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Validation_stops_on_first_rule_level_failure_and_evaluates_other_rules_when_global_rule_Stop()
    {
        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;

        var validator = new DefaultCascadeValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(3, result.Errors.Count);
    }

    [Fact]
    public void Validation_stops_after_first_rule_failure_when_global_class_Stop()
    {
        ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Stop;

        var validator = new DefaultCascadeValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void Validation_stops_on_first_rule_level_failure_when_RuleLevelCascadeMode_Stop()
    {
        var validator = new RuleLevelStopValidator();
        var result = validator.Validate(new Person { Surname = "x", Forename = "x", Email = "x" });
        Assert.Equal(3, result.Errors.Count);
    }

    [Fact]
    public void Validation_stops_after_first_rule_failure_when_ClassLevelCascadeMode_Stop()
    {
        var validator = new ClassLevelStopValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void Validation_stops_on_first_failure_when_both_ClassAndRuleLevelCascadeMode_Stop()
    {
        var validator = new BothStopValidator();
        var result = validator.Validate(new Person());
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Validation_continues_when_RuleLevel_Stop_and_rule_override_Continue()
    {
        var validator = new RuleOverrideContinueValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(4, result.Errors.Count);
    }

    [Fact]
    public void Validation_stops_when_RuleLevel_Continue_and_rule_override_Stop()
    {
        var validator = new RuleOverrideStopValidator();
        var result = validator.Validate(new Person());
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Validation_continues_to_second_validator_when_first_succeeds_and_Stop()
    {
        var validator = new SecondValidatorReachedValidator();
        var result = validator.Validate(new Person { Surname = "x" });
        Assert.False(result.IsValid);
        Assert.Equal("LengthValidator", Assert.Single(result.Errors).ErrorCode);
    }

    [Fact]
    public void Cascade_mode_can_be_set_after_validator_instantiated()
    {
        var validator = new SingleRuleValidator
        {
            RuleLevelCascadeMode = CascadeMode.Stop,
        };
        var result = validator.Validate(new Person());
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Happy_path_with_cascade_stop_allocates_zero_bytes()
    {
        var validator = new BothStopValidator();
        var valid = new Person { Surname = "Foo", Forename = "Foo" };

        var warmup = validator.Validate(valid);
        Assert.True(warmup.IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(valid);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(result.IsValid);
        Assert.Equal(0, after - before);
    }
}
