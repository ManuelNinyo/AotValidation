#pragma warning disable MA0048 // Source-generated JSON test wrapper colocated with test class.
using System.Text.Json;
using System.Text.Json.Serialization;
using AotValidation.Results;
using Xunit;
using BridgeFailure = FluentValidation.Results.ValidationFailure;
using BridgeJsonContext = FluentValidation.Results.FluentValidationJsonSerializerContext;
using BridgeResult = FluentValidation.Results.ValidationResult;

namespace AotValidation.Tests;

internal sealed class ValidationEnvelope
{
    public string? RequestId { get; set; }

    public ValidationResult? Result { get; set; }
}

[JsonSerializable(typeof(ValidationEnvelope))]
internal sealed partial class ValidationEnvelopeJsonContext : JsonSerializerContext
{
}

public sealed class JsonSerializationTests
{
    [Fact]
    public void SystemTextJson_deserialization_matches_expected_ValidationResult_shape()
    {
        var validationResult = new ValidationResult
        {
            Errors =
            {
                new ValidationFailure("MyProperty1", "Invalid MyProperty1"),
                new ValidationFailure("MyProperty2", "Invalid MyProperty2"),
            },
            RuleSetsExecuted = ["Test1"],
        };

        var serialized = JsonSerializer.Serialize(validationResult, AotValidationJsonSerializerContext.Default.ValidationResult);
        var deserialized = JsonSerializer.Deserialize(serialized, AotValidationJsonSerializerContext.Default.ValidationResult);

        Assert.NotNull(deserialized);
        Assert.False(deserialized.IsValid);
        Assert.Equal(2, deserialized.Errors.Count);
        Assert.Equal("MyProperty1", deserialized.Errors[0].PropertyName);
        Assert.Equal("MyProperty2", deserialized.Errors[1].PropertyName);
        Assert.Equal("Invalid MyProperty1", deserialized.Errors[0].ErrorMessage);
        Assert.Equal("Invalid MyProperty2", deserialized.Errors[1].ErrorMessage);
        Assert.NotNull(deserialized.RuleSetsExecuted);
        Assert.Single(deserialized.RuleSetsExecuted);
        Assert.Equal("Test1", deserialized.RuleSetsExecuted[0]);
    }

    [Fact]
    public void Bridge_SystemTextJson_deserialization_matches_expected_ValidationResult_shape()
    {
        var validationResult = new BridgeResult
        {
            Errors =
            {
                new BridgeFailure("MyProperty1", "Invalid MyProperty1"),
                new BridgeFailure("MyProperty2", "Invalid MyProperty2"),
            },
            RuleSetsExecuted = ["Test1"],
        };

        var serialized = JsonSerializer.Serialize(validationResult, BridgeJsonContext.Default.ValidationResult);
        var deserialized = JsonSerializer.Deserialize(serialized, BridgeJsonContext.Default.ValidationResult);

        Assert.NotNull(deserialized);
        Assert.False(deserialized.IsValid);
        Assert.Equal(2, deserialized.Errors.Count);
        Assert.Equal("MyProperty1", deserialized.Errors[0].PropertyName);
        Assert.Equal("MyProperty2", deserialized.Errors[1].PropertyName);
        Assert.Equal("Invalid MyProperty1", deserialized.Errors[0].ErrorMessage);
        Assert.Equal("Invalid MyProperty2", deserialized.Errors[1].ErrorMessage);
        Assert.NotNull(deserialized.RuleSetsExecuted);
        Assert.Single(deserialized.RuleSetsExecuted);
        Assert.Equal("Test1", deserialized.RuleSetsExecuted[0]);
    }

    [Fact]
    public void ValidationResult_Valid_roundtrips_as_valid_empty_result()
    {
        var serialized = JsonSerializer.Serialize(ValidationResult.Valid, AotValidationJsonSerializerContext.Default.ValidationResult);
        var deserialized = JsonSerializer.Deserialize(serialized, AotValidationJsonSerializerContext.Default.ValidationResult);

        Assert.NotNull(deserialized);
        Assert.True(deserialized.IsValid);
        Assert.Empty(deserialized.Errors);
        Assert.Null(deserialized.RuleSetsExecuted);
    }

    [Fact]
    public void ValidationFailure_with_rich_metadata_roundtrips_without_reflection()
    {
        var guid = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var failure = new ValidationFailure("Amount", "Amount must be positive.", -42.5m)
        {
            Severity = Severity.Warning,
            ErrorCode = "AMOUNT_NEG",
            CustomState = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["TraceId"] = guid,
                ["Retryable"] = true,
                ["Attempts"] = 3,
                ["Tags"] = new[] { "billing", "high" },
            },
            FormattedMessagePlaceholderValues = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["PropertyName"] = "Amount",
                ["PropertyValue"] = -42.5m,
                ["MinValue"] = 0,
            },
        };

        var serialized = JsonSerializer.Serialize(failure, AotValidationJsonSerializerContext.Default.ValidationFailure);
        var deserialized = JsonSerializer.Deserialize(serialized, AotValidationJsonSerializerContext.Default.ValidationFailure);

        Assert.NotNull(deserialized);
        Assert.Equal("Amount", deserialized.PropertyName);
        Assert.Equal("Amount must be positive.", deserialized.ErrorMessage);
        Assert.Equal(Severity.Warning, deserialized.Severity);
        Assert.Equal("AMOUNT_NEG", deserialized.ErrorCode);

        var attempted = Assert.IsType<JsonElement>(deserialized.AttemptedValue);
        Assert.Equal(-42.5m, attempted.GetDecimal());

        var customState = Assert.IsType<JsonElement>(deserialized.CustomState);
        Assert.Equal(guid.ToString(), customState.GetProperty("TraceId").GetString());
        Assert.True(customState.GetProperty("Retryable").GetBoolean());
        Assert.Equal(3, customState.GetProperty("Attempts").GetInt32());

        Assert.NotNull(deserialized.FormattedMessagePlaceholderValues);
        Assert.Equal("Amount", Assert.IsType<JsonElement>(deserialized.FormattedMessagePlaceholderValues["PropertyName"]).GetString());
        Assert.Equal(-42.5m, Assert.IsType<JsonElement>(deserialized.FormattedMessagePlaceholderValues["PropertyValue"]).GetDecimal());
        Assert.Equal(0, Assert.IsType<JsonElement>(deserialized.FormattedMessagePlaceholderValues["MinValue"]).GetInt32());
    }

    [Fact]
    public void ValidationFailure_supports_camelCase_naming_policy_and_string_severity()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        var context = new AotValidationJsonSerializerContext(options);

        var result = new ValidationResult([
            new ValidationFailure("Email", "Invalid email", "bad@")
            {
                Severity = Severity.Info,
                ErrorCode = "EMAIL_ERR",
            },
        ]);

        var json = JsonSerializer.Serialize(result, context.ValidationResult);
        Assert.Contains("\"isValid\":false", json, StringComparison.Ordinal);
        Assert.Contains("\"propertyName\":\"Email\"", json, StringComparison.Ordinal);
        Assert.Contains("\"errorCode\":\"EMAIL_ERR\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("ruleSetsExecuted", json, StringComparison.Ordinal);

        var roundTripped = JsonSerializer.Deserialize(json, context.ValidationResult);
        Assert.NotNull(roundTripped);
        Assert.Single(roundTripped.Errors);
        Assert.Equal("Email", roundTripped.Errors[0].PropertyName);
        Assert.Equal(Severity.Info, roundTripped.Errors[0].Severity);
        Assert.Equal("EMAIL_ERR", roundTripped.Errors[0].ErrorCode);

        const string stringSeverityJson = """{"propertyName":"Name","errorMessage":"Required","severity":"Warning"}""";
        var fromStringSeverity = JsonSerializer.Deserialize(stringSeverityJson, context.ValidationFailure);
        Assert.NotNull(fromStringSeverity);
        Assert.Equal(Severity.Warning, fromStringSeverity.Severity);
    }

    [Fact]
    public void ValidationResult_embedded_in_user_source_generated_context_roundtrips()
    {
        var envelope = new ValidationEnvelope
        {
            RequestId = "req-123",
            Result = new ValidationResult([new ValidationFailure("Code", "Code is required.", string.Empty)])
            {
                RuleSetsExecuted = ["default"],
            },
        };

        var json = JsonSerializer.Serialize(envelope, ValidationEnvelopeJsonContext.Default.ValidationEnvelope);
        var deserialized = JsonSerializer.Deserialize(json, ValidationEnvelopeJsonContext.Default.ValidationEnvelope);

        Assert.NotNull(deserialized);
        Assert.Equal("req-123", deserialized.RequestId);
        Assert.NotNull(deserialized.Result);
        Assert.False(deserialized.Result.IsValid);
        Assert.Single(deserialized.Result.Errors);
        Assert.Equal("Code", deserialized.Result.Errors[0].PropertyName);
        Assert.NotNull(deserialized.Result.RuleSetsExecuted);
        Assert.Equal(["default"], deserialized.Result.RuleSetsExecuted);
    }

    [Fact]
    public void Bridge_ValidationFailure_preserves_bridge_severity_and_unregistered_custom_state()
    {
        var failure = new BridgeFailure("Status", "Invalid status", new Uri("https://example.test/status"))
        {
            Severity = FluentValidation.Severity.Info,
            ErrorCode = "STATUS_01",
            CustomState = new UnregisteredCustomState("ctx-9"),
        };

        var json = JsonSerializer.Serialize(failure, BridgeJsonContext.Default.ValidationFailure);
        var deserialized = JsonSerializer.Deserialize(json, BridgeJsonContext.Default.ValidationFailure);

        Assert.NotNull(deserialized);
        Assert.Equal(FluentValidation.Severity.Info, deserialized.Severity);
        Assert.Equal("STATUS_01", deserialized.ErrorCode);
        Assert.Equal("https://example.test/status", Assert.IsType<JsonElement>(deserialized.AttemptedValue).GetString());
        Assert.Equal("ctx-9", Assert.IsType<JsonElement>(deserialized.CustomState).GetString());
    }

    private sealed class UnregisteredCustomState(string label)
    {
        public override string ToString() => label;
    }
}
