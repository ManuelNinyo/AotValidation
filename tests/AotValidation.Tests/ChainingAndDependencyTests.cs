using System.Linq.Expressions;
using AotValidation.Internal;
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

public sealed class ChainingAndDependencyTests
{
    internal sealed class Country
    {
        public string? Name { get; set; }
    }

    internal sealed class Address
    {
        public string? Postcode { get; set; }
        public Country? Country { get; set; }
    }

    internal sealed class Person
    {
        public string? Surname { get; set; }
        public string? Forename { get; set; }
        public Address? Address { get; set; }
    }

    private sealed class ChainedOptionsValidator : AbstractValidator<Person>
    {
        public ChainedOptionsValidator()
        {
            RuleFor(x => x.Surname)
                .NotNull()
                .WithMessage("null")
                .Equal("foo")
                .WithMessage("equal");
        }
    }

    private sealed class DependentRuleValidator : AbstractValidator<Person>
    {
        public DependentRuleValidator()
        {
            RuleFor(x => x.Surname).NotNull()
                .DependentRules(() =>
                {
                    RuleFor(x => x.Forename).NotNull();
                });
        }
    }

    private sealed class NestedDependentRuleValidator : AbstractValidator<Person>
    {
        public NestedDependentRuleValidator()
        {
            RuleFor(x => x.Surname).NotNull()
                .DependentRules(() =>
                {
                    RuleFor(x => x.Forename).NotNull()
                        .DependentRules(() =>
                        {
                            RuleFor(x => x.Forename).NotEqual("foo");
                        });
                });
        }
    }

    private sealed class IndependentAndDependentValidator : AbstractValidator<Person>
    {
        public IndependentAndDependentValidator()
        {
            RuleFor(x => x.Address).NotNull();
            RuleFor(x => x.Surname).NotNull()
                .DependentRules(() =>
                {
                    RuleFor(x => x.Forename).NotNull();
                });
        }
    }

    private sealed class NestedPropertyValidator : AbstractValidator<Person>
    {
        public NestedPropertyValidator()
        {
            RuleFor(x => x.Forename).NotNull();
            RuleFor(x => x.Address).NotNull()
                .DependentRules(() =>
                {
#pragma warning disable CS8602 // Nested property access is guarded by DependentRules after NotNull().
                    RuleFor(x => x.Address.Postcode).NotNull();
                    RuleFor(x => x.Address.Country).NotNull()
                        .DependentRules(() =>
                        {
                            RuleFor(x => x.Address.Country.Name).NotNull();
                        });
#pragma warning restore CS8602
                });
        }
    }

    private sealed class DummyValidator : AbstractValidator<Person>
    {
    }

    [Fact]
    public void Options_apply_only_to_current_validator()
    {
        var validator = new ChainedOptionsValidator();
        var results = validator.Validate(new Person());
        Assert.Equal(2, results.Errors.Count);
        Assert.Equal("null", results.Errors[0].ErrorMessage);
        Assert.Equal("equal", results.Errors[1].ErrorMessage);
    }

    [Fact]
    public void Invokes_dependent_rule_if_parent_rule_passes()
    {
        var validator = new DependentRuleValidator();
        var results = validator.Validate(new Person { Surname = "foo" });
        Assert.Equal("Forename", Assert.Single(results.Errors).PropertyName);
    }

    [Fact]
    public void Does_not_invoke_dependent_rule_if_parent_rule_fails()
    {
        var validator = new DependentRuleValidator();
        var results = validator.Validate(new Person { Surname = null });
        Assert.Equal("Surname", Assert.Single(results.Errors).PropertyName);
    }

    [Fact]
    public void Nested_dependent_rules_execute_in_hierarchy()
    {
        var validator = new NestedDependentRuleValidator();

        var failTop = validator.Validate(new Person { Surname = null, Forename = "foo" });
        Assert.Equal("Surname", Assert.Single(failTop.Errors).PropertyName);

        var failMiddle = validator.Validate(new Person { Surname = "bar", Forename = null });
        Assert.Equal("Forename", Assert.Single(failMiddle.Errors).PropertyName);
        Assert.Equal("NotNullValidator", failMiddle.Errors[0].ErrorCode);

        var failLeaf = validator.Validate(new Person { Surname = "bar", Forename = "foo" });
        Assert.Equal("Forename", Assert.Single(failLeaf.Errors).PropertyName);
        Assert.Equal("NotEqualValidator", failLeaf.Errors[0].ErrorCode);

        var valid = validator.Validate(new Person { Surname = "bar", Forename = "baz" });
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void Dependent_rule_still_executes_when_unrelated_earlier_rule_fails()
    {
        var validator = new IndependentAndDependentValidator();
        var results = validator.Validate(new Person { Address = null, Surname = "ok", Forename = null });
        Assert.Equal(2, results.Errors.Count);
        Assert.Equal("Address", results.Errors[0].PropertyName);
        Assert.Equal("Forename", results.Errors[1].PropertyName);
    }

    [Fact]
    public void Validates_chained_nested_properties_safely_with_dependent_rules()
    {
        var validator = new NestedPropertyValidator();

        // Null Address should not throw NullReferenceException
        var nullAddress = validator.Validate(new Person { Forename = "Ada", Address = null });
        Assert.Equal("Address", Assert.Single(nullAddress.Errors).PropertyName);

        // Non-null Address with nested Country
        var nested = validator.Validate(new Person
        {
            Address = new Address { Country = new Country() },
        });
        Assert.Equal(3, nested.Errors.Count);
        Assert.Equal("Forename", nested.Errors[0].PropertyName);
        Assert.Equal("Address.Postcode", nested.Errors[1].PropertyName);
        Assert.Equal("Address.Country.Name", nested.Errors[2].PropertyName);
    }

    [Fact]
    public void RuleBuilder_options_throw_ArgumentNullException_on_null_arguments()
    {
        var validator = new DummyValidator();
        var rule = validator.RuleFor(x => x.Surname).NotNull();

        Assert.Throws<ArgumentNullException>(() => rule.WithMessage((string)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithMessage((Func<Person, string>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithMessage((Func<Person, string?, string>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithErrorCode(null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithName((string)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithName((Func<Person, string>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.OverridePropertyName((string)null!));
        Assert.Throws<ArgumentNullException>(() => rule.OverridePropertyName((Expression<Func<Person, object?>>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithSeverity((Func<Person, Severity>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithSeverity((Func<Person, string?, Severity>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithState((Func<Person, object?>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.WithState((Func<Person, string?, object?>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.DependentRules(null!));
        Assert.Throws<ArgumentNullException>(() => rule.OnFailure((Action<Person>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.OnFailure((Action<Person, string?>)null!));
        Assert.Throws<ArgumentNullException>(() => rule.OnFailure((Action<Person, string?, ValidationFailure>)null!));
    }

    [Fact]
    public void GetMember_extracts_member_or_returns_null_for_non_member_expression()
    {
        Expression<Func<Person, string?>> memberExpr = person => person.Surname;
        var member = memberExpr.GetMember();
        Assert.NotNull(member);
        Assert.Equal("Surname", member.Name);

        Expression<Func<Person, string>> constantExpr = person => "Foo";
        Assert.Null(constantExpr.GetMember());
    }

    [Theory]
    [InlineData("DateOfBirth", "Date Of Birth")]
    [InlineData("DATEOFBIRTH", "DATEOFBIRTH")]
    [InlineData("dateOfBirth", "date Of Birth")]
    [InlineData("dateofbirth", "dateofbirth")]
    [InlineData("Date_Of_Birth", "Date_ Of_ Birth")]
    [InlineData("Name2", "Name2")]
    [InlineData("ProductID", "Product ID")]
    [InlineData("MyTVRemote", "My TV Remote")]
    [InlineData("TVRemote", "TV Remote")]
    [InlineData("XCopy", "X Copy")]
    [InlineData("ThisXCopy", "This X Copy")]
    [InlineData("Address.Line1", "Address Line1")]
    [InlineData("Address..Line1", "Address. Line1")]
    [InlineData("address.Line1", "address Line1")]
    [InlineData("addressLine1", "address Line1")]
    [InlineData("address.line1", "address.line1")]
    [InlineData("address.line1.", "address.line1.")]
    public void SplitPascalCase_matches_FluentValidation_cases(string input, string expected)
    {
        Assert.Equal(expected, input.SplitPascalCase());
    }

    [Fact]
    public void SplitPascalCase_returns_null_for_null_input()
    {
        Assert.Null(ExtensionsInternal.SplitPascalCase(null));
    }

    [Fact]
    public void Happy_path_with_chaining_and_dependent_rules_allocates_zero_bytes()
    {
        var validator = new NestedDependentRuleValidator();
        var valid = new Person { Surname = "Smith", Forename = "Ada" };

        var warmup = validator.Validate(valid);
        Assert.True(warmup.IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(valid);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(result.IsValid);
        Assert.Equal(0, after - before);
    }
}
