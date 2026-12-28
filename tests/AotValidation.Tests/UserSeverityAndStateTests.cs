using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

[Collection("GlobalValidatorOptions")]
public sealed class UserSeverityAndStateTests : IDisposable
{
    internal sealed class Person
    {
        public int Age { get; set; }
        public string? Surname { get; set; }
    }

    internal static class FailureTracker
    {
        public static List<string> Events { get; } = [];
    }

    private sealed class InfoSeverityValidator : AbstractValidator<Person>
    {
        public InfoSeverityValidator()
        {
            RuleFor(x => x.Surname).NotNull().WithSeverity(Severity.Info);
        }
    }

    private sealed class DefaultSeverityValidator : AbstractValidator<Person>
    {
        public DefaultSeverityValidator()
        {
            RuleFor(x => x.Surname).NotNull();
        }
    }

    private sealed class ConditionalSeverityValidator : AbstractValidator<Person>
    {
        public ConditionalSeverityValidator()
        {
            RuleFor(x => x.Surname).NotNull().WithSeverity(x => x.Age > 10 ? Severity.Info : Severity.Warning);
        }
    }

    private sealed class LastSeverityWinsValidator : AbstractValidator<Person>
    {
        public LastSeverityWinsValidator()
        {
            RuleFor(x => x.Surname).NotNull().WithSeverity(x => Severity.Warning).WithSeverity(Severity.Info);
        }
    }

    private sealed class UserStateValidator : AbstractValidator<Person>
    {
        public UserStateValidator()
        {
            RuleFor(x => x.Surname).NotNull().WithState(x => "foo");
        }
    }

    private sealed class InstanceAndValueStateValidator : AbstractValidator<Person>
    {
        public InstanceAndValueStateValidator()
        {
            RuleFor(x => x.Surname).Equal("valid").WithState((p, val) => (p.Age, val));
        }
    }

    private sealed class OnFailureCallbacksValidator : AbstractValidator<Person>
    {
        public OnFailureCallbacksValidator()
        {
            RuleFor(x => x.Surname)
                .NotNull()
                .OnFailure(p => FailureTracker.Events.Add($"p:{p.Age}"))
                .OnFailure((p, v) => FailureTracker.Events.Add($"pv:{p.Age}:{v ?? "null"}"))
                .OnFailure((p, v, f) => FailureTracker.Events.Add($"pvf:{f.PropertyName}:{f.ErrorCode}"));
        }
    }

    public UserSeverityAndStateTests()
    {
        ValidatorOptions.Global.Severity = Severity.Error;
        ValidatorOptions.Global.OnFailureCreated = null;
        FailureTracker.Events.Clear();
    }

    public void Dispose()
    {
        ValidatorOptions.Global.Severity = Severity.Error;
        ValidatorOptions.Global.OnFailureCreated = null;
        FailureTracker.Events.Clear();
    }

    [Fact]
    public void Stores_user_severity_against_validation_failure()
    {
        var validator = new InfoSeverityValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(Severity.Info, Assert.Single(result.Errors).Severity);
    }

    [Fact]
    public void Defaults_user_severity_to_error()
    {
        var validator = new DefaultSeverityValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(Severity.Error, Assert.Single(result.Errors).Severity);
    }

    [Theory]
    [InlineData(Severity.Error)]
    [InlineData(Severity.Info)]
    [InlineData(Severity.Warning)]
    public void Default_severity_can_be_overridden_by_global_options(Severity severity)
    {
        ValidatorOptions.Global.Severity = severity;
        var validator = new DefaultSeverityValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(severity, Assert.Single(result.Errors).Severity);
    }

    [Fact]
    public void Can_provide_conditional_severity()
    {
        var validator = new ConditionalSeverityValidator();
        var person = new Person { Age = 5 };

        var result = validator.Validate(person);
        Assert.Equal(Severity.Warning, Assert.Single(result.Errors).Severity);

        person.Age = 100;
        result = validator.Validate(person);
        Assert.Equal(Severity.Info, Assert.Single(result.Errors).Severity);
    }

    [Fact]
    public void Should_use_last_supplied_severity()
    {
        var validator = new LastSeverityWinsValidator();
        var result = validator.Validate(new Person());
        Assert.Equal(Severity.Info, Assert.Single(result.Errors).Severity);
    }

    [Fact]
    public void Stores_user_state_against_validation_failure()
    {
        var validator = new UserStateValidator();
        var result = validator.Validate(new Person());
        Assert.Equal("foo", Assert.Single(result.Errors).CustomState);
    }

    [Fact]
    public void Can_provide_state_with_instance_and_property_value()
    {
        var validator = new InstanceAndValueStateValidator();
        var result = validator.Validate(new Person { Age = 25, Surname = "wrong" });
        var state = Assert.IsType<(int, string?)>(Assert.Single(result.Errors).CustomState);
        Assert.Equal((25, "wrong"), state);
    }

    [Fact]
    public void Runs_global_OnFailureCreated_hook_when_failure_created()
    {
        ValidatorOptions.Global.OnFailureCreated = (failure, context, propertyValue, rule, component) =>
        {
            failure.PropertyName = "Foo";
            return failure;
        };

        var validator = new DefaultSeverityValidator();
        var result = validator.Validate(new Person());
        Assert.Equal("Foo", Assert.Single(result.Errors).PropertyName);
    }

    [Fact]
    public void Runs_rule_level_OnFailure_callbacks_only_on_failure()
    {
        var validator = new OnFailureCallbacksValidator();

        // Happy path: no callbacks invoked
        var validResult = validator.Validate(new Person { Age = 30, Surname = "Doe" });
        Assert.True(validResult.IsValid);
        Assert.Empty(FailureTracker.Events);

        // Failure path: all 3 callbacks invoked in order
        var invalidResult = validator.Validate(new Person { Age = 30, Surname = null });
        Assert.False(invalidResult.IsValid);
        Assert.Equal(["p:30", "pv:30:null", "pvf:Surname:NotNullValidator"], FailureTracker.Events);
    }

    [Fact]
    public void Happy_path_with_severity_state_and_onFailure_allocates_zero_bytes()
    {
        var validator = new OnFailureCallbacksValidator();
        var valid = new Person { Age = 20, Surname = "Ada" };

        var warmup = validator.Validate(valid);
        Assert.True(warmup.IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(valid);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(result.IsValid);
        Assert.Equal(0, after - before);
    }
}
