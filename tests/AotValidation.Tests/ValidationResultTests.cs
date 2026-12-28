#pragma warning disable MA0048 // Source-generated JSON context colocated with test class.
using System.Text.Json;
using System.Text.Json.Serialization;
using AotValidation.Results;
using Xunit;

namespace AotValidation.Tests;

[JsonSerializable(typeof(ValidationResult))]
[JsonSerializable(typeof(ValidationFailure))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
internal sealed partial class ValidationResultJsonContext : JsonSerializerContext
{
}

public sealed class ValidationResultTests
{
    [Fact]
    public void Should_be_valid_when_there_are_no_errors()
    {
        var result = new ValidationResult();

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Null(result.RuleSetsExecuted);
    }

    [Fact]
    public void Should_not_be_valid_when_there_are_errors()
    {
        var result = new ValidationResult([new ValidationFailure(null!, null!), new ValidationFailure(null!, null!)]);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_add_errors()
    {
        var result = new ValidationResult([new ValidationFailure(null!, null!), new ValidationFailure(null!, null!)]);

        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void Constructor_FiltersNullFailures_AndCopiesInputList()
    {
        var input = new List<ValidationFailure>
        {
            new("Prop1", "Error1"),
            null!,
            new("Prop2", "Error2"),
        };

        var result = new ValidationResult(input);
        input.Add(new ValidationFailure("Prop3", "Error3"));

        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Prop1", result.Errors[0].PropertyName);
        Assert.Equal("Prop2", result.Errors[1].PropertyName);
    }

    [Fact]
    public void Constructor_WithNullFailures_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ValidationResult((IEnumerable<ValidationFailure>)null!));
    }

    [Fact]
    public void ErrorsSetter_FiltersNullFailures_AndThrowsOnNull()
    {
        var result = new ValidationResult();
        Assert.Throws<ArgumentNullException>(() => result.Errors = null!);

        result.Errors = [new ValidationFailure("A", "Error A"), null!, new ValidationFailure("B", "Error B")];

        Assert.Equal(2, result.Errors.Count);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Constructor_CombiningOtherResults_CombinesErrorsAndDeduplicatesRuleSets()
    {
        var first = new ValidationResult([new ValidationFailure("P1", "E1")])
        {
            RuleSetsExecuted = ["default", "names"],
        };
        var second = new ValidationResult([new ValidationFailure("P2", "E2")])
        {
            RuleSetsExecuted = ["names", "billing"],
        };
        var third = new ValidationResult();

        var combined = new ValidationResult([first, null!, second, third]);

        Assert.Equal(2, combined.Errors.Count);
        Assert.Equal("P1", combined.Errors[0].PropertyName);
        Assert.Equal("P2", combined.Errors[1].PropertyName);
        Assert.NotNull(combined.RuleSetsExecuted);
        Assert.Equal(["default", "names", "billing"], combined.RuleSetsExecuted);
    }

    [Fact]
    public void Constructor_CombiningOtherResults_WithNoRuleSets_SetsEmptyRuleSetsArray()
    {
        var combined = new ValidationResult([new ValidationResult(), new ValidationResult([new ValidationFailure("P", "E")])]);

        Assert.Single(combined.Errors);
        Assert.NotNull(combined.RuleSetsExecuted);
        Assert.Empty(combined.RuleSetsExecuted);
    }

    [Fact]
    public void Constructor_CombiningOtherResults_WithNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ValidationResult((IEnumerable<ValidationResult>)null!));
    }

    [Fact]
    public void ValidSingleton_IsImmutable_AndIsolatedFromNewInstances()
    {
        var mutable = new ValidationResult();
        mutable.Errors.Add(new ValidationFailure("Name", "Required"));

        Assert.False(mutable.IsValid);
        Assert.True(ValidationResult.Valid.IsValid);
        Assert.Empty(ValidationResult.Valid.Errors);
        Assert.Null(ValidationResult.Valid.RuleSetsExecuted);

        Assert.Throws<InvalidOperationException>(() => ValidationResult.Valid.Errors = []);
        Assert.Throws<InvalidOperationException>(() => ValidationResult.Valid.RuleSetsExecuted = ["default"]);
    }

    [Fact]
    public void Can_serialize_result()
    {
        var result = new ValidationResult([new ValidationFailure("Property", "Error")]);
        var serialized = JsonSerializer.Serialize(result, ValidationResultJsonContext.Default.ValidationResult);
        var deserialized = JsonSerializer.Deserialize(serialized, ValidationResultJsonContext.Default.ValidationResult);

        Assert.NotNull(deserialized);
        Assert.Single(deserialized.Errors);
        Assert.Equal("Error", deserialized.Errors[0].ErrorMessage);
        Assert.Equal("Property", deserialized.Errors[0].PropertyName);
    }

    [Fact]
    public void Can_serialize_failure()
    {
        var failure = new ValidationFailure("Property", "Error", "BadValue")
        {
            Severity = Severity.Warning,
            ErrorCode = "ERR001",
            CustomState = "Custom",
            FormattedMessagePlaceholderValues = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["PropertyName"] = "Property",
            },
        };

        var serialized = JsonSerializer.Serialize(failure, ValidationResultJsonContext.Default.ValidationFailure);
        var deserialized = JsonSerializer.Deserialize(serialized, ValidationResultJsonContext.Default.ValidationFailure);

        Assert.NotNull(deserialized);
        Assert.Equal("Property", deserialized.PropertyName);
        Assert.Equal("Error", deserialized.ErrorMessage);
        Assert.Equal(Severity.Warning, deserialized.Severity);
        Assert.Equal("ERR001", deserialized.ErrorCode);
        Assert.NotNull(deserialized.FormattedMessagePlaceholderValues);
        Assert.True(deserialized.FormattedMessagePlaceholderValues.ContainsKey("PropertyName"));
    }

    [Fact]
    public void ValidationFailure_DefaultAndParameterizedConstructors_SetExpectedProperties()
    {
        var empty = new ValidationFailure();
        Assert.Equal(string.Empty, empty.PropertyName);
        Assert.Equal(string.Empty, empty.ErrorMessage);
        Assert.Null(empty.AttemptedValue);
        Assert.Null(empty.CustomState);
        Assert.Equal(Severity.Error, empty.Severity);
        Assert.Null(empty.ErrorCode);
        Assert.Null(empty.FormattedMessagePlaceholderValues);
        Assert.Equal(string.Empty, empty.ToString());

        var twoArg = new ValidationFailure("Name", "Required");
        Assert.Equal("Name", twoArg.PropertyName);
        Assert.Equal("Required", twoArg.ErrorMessage);
        Assert.Null(twoArg.AttemptedValue);
        Assert.Equal("Required", twoArg.ToString());

        var threeArg = new ValidationFailure("Age", "Must be positive", -5)
        {
            CustomState = 42,
            Severity = Severity.Info,
            ErrorCode = "AGE_NEG",
            FormattedMessagePlaceholderValues = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["PropertyValue"] = -5,
            },
        };
        Assert.Equal(-5, threeArg.AttemptedValue);
        Assert.Equal(42, threeArg.CustomState);
        Assert.Equal(Severity.Info, threeArg.Severity);
        Assert.Equal("AGE_NEG", threeArg.ErrorCode);
        Assert.Equal(-5, threeArg.FormattedMessagePlaceholderValues!["PropertyValue"]);
        Assert.Equal("Must be positive", threeArg.ToString());

        var nullMessage = new ValidationFailure(null!, null!);
        Assert.Equal(string.Empty, nullMessage.ToString());
    }

    [Fact]
    public void ToString_return_empty_string_when_there_is_no_error()
    {
        var result = new ValidationResult();

        Assert.Empty(result.ToString());
    }

    [Fact]
    public void ToString_return_single_error_message_without_separator()
    {
        var result = new ValidationResult([new ValidationFailure("property1", "only error")]);

        Assert.Equal("only error", result.ToString());
        Assert.Equal("only error", result.ToString("~"));
    }

    [Fact]
    public void ToString_return_error_messages_with_newline_as_separator()
    {
        const string errorMessage1 = "expected error message 1";
        const string errorMessage2 = "expected error message 2";
        var expected = errorMessage1 + Environment.NewLine + errorMessage2;

        var result = new ValidationResult([
            new ValidationFailure("property1", errorMessage1),
            new ValidationFailure("property2", errorMessage2),
        ]);

        Assert.Equal(expected, result.ToString());
    }

    [Fact]
    public void ToString_return_error_messages_with_given_separator()
    {
        const string errorMessage1 = "expected error message 1";
        const string errorMessage2 = "expected error message 2";
        const string separator = "~";

        var result = new ValidationResult([
            new ValidationFailure("property1", errorMessage1),
            new ValidationFailure("property2", errorMessage2),
        ]);

        Assert.Equal(errorMessage1 + separator + errorMessage2, result.ToString(separator));
    }

    [Fact]
    public void ToString_with_null_separator_concatenates_messages()
    {
        var result = new ValidationResult([
            new ValidationFailure("p1", "E1"),
            new ValidationFailure("p2", "E2"),
        ]);

        Assert.Equal("E1E2", result.ToString(null));
    }

    [Fact]
    public void ToDictionary_ReturnsEmptyDictionary_WhenValid()
    {
        var dict = new ValidationResult().ToDictionary();

        Assert.Empty(dict);
    }

    [Fact]
    public void ToDictionary_GroupsErrorsByPropertyName_PreservingOrderAndDuplicates()
    {
        var result = new ValidationResult([
            new ValidationFailure(string.Empty, "Model error"),
            new ValidationFailure("Name", "Error 1"),
            new ValidationFailure("Name", "Error 1"),
            new ValidationFailure("Name", "Error 2"),
            new ValidationFailure("Email", "Invalid email"),
        ]);

        var dict = result.ToDictionary();

        Assert.Equal(3, dict.Count);
        Assert.Equal(["Model error"], dict[string.Empty]);
        Assert.Equal(["Error 1", "Error 1", "Error 2"], dict["Name"]);
        Assert.Equal(["Invalid email"], dict["Email"]);
    }

    [Fact]
    public void ToDictionary_ThrowsArgumentNullException_WhenPropertyNameIsNull()
    {
        var result = new ValidationResult([new ValidationFailure(null!, "Error")]);

        Assert.Throws<ArgumentNullException>(() => result.ToDictionary());
    }

    [Fact]
    public void Bridge_ValidationResult_MatchesCoreSemantics()
    {
        var r1 = new FluentValidation.Results.ValidationResult([
            new FluentValidation.Results.ValidationFailure("P1", "E1"),
            null!,
            new FluentValidation.Results.ValidationFailure("P1", "E2"),
        ])
        {
            RuleSetsExecuted = ["rs1", "rs2"],
        };
        var r2 = new FluentValidation.Results.ValidationResult([
            new FluentValidation.Results.ValidationFailure("P2", "E3")
            {
                CustomState = "state",
                ErrorCode = "CODE",
                Severity = FluentValidation.Severity.Warning,
                FormattedMessagePlaceholderValues = new Dictionary<string, object?>(StringComparer.Ordinal) { ["k"] = "v" },
            },
        ])
        {
            RuleSetsExecuted = ["rs2", "rs3"],
        };

        var combined = new FluentValidation.Results.ValidationResult([r1, r2]);

        Assert.False(combined.IsValid);
        Assert.Equal(3, combined.Errors.Count);
        Assert.NotNull(combined.RuleSetsExecuted);
        Assert.Equal(["rs1", "rs2", "rs3"], combined.RuleSetsExecuted);
        Assert.Equal($"E1{Environment.NewLine}E2{Environment.NewLine}E3", combined.ToString());
        Assert.Equal("E1|E2|E3", combined.ToString("|"));

        var dict = combined.ToDictionary();
        Assert.Equal(["E1", "E2"], dict["P1"]);
        Assert.Equal(["E3"], dict["P2"]);

        Assert.Throws<InvalidOperationException>(() => FluentValidation.Results.ValidationResult.Valid.Errors = []);
        Assert.Throws<InvalidOperationException>(() => FluentValidation.Results.ValidationResult.Valid.RuleSetsExecuted = ["a"]);

        var mutable = new FluentValidation.Results.ValidationResult();
        mutable.Errors.Add(new FluentValidation.Results.ValidationFailure("X", "Y"));
        Assert.True(FluentValidation.Results.ValidationResult.Valid.IsValid);
    }
}
