#pragma warning disable MA0048 // Bridge converters for ValidationResult and ValidationFailure are colocated.
using System.Text.Json;
using System.Text.Json.Serialization;
using AotValidation.Internal;

namespace FluentValidation.Results;

/// <summary>
/// AOT-safe, zero-reflection <see cref="JsonConverter{T}"/> for bridge <see cref="ValidationFailure"/>.
/// </summary>
public sealed class ValidationFailureJsonConverter : JsonConverter<ValidationFailure>
{
    /// <inheritdoc />
    public override ValidationFailure? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject token for ValidationFailure, got {reader.TokenType}.");
        }

        var failure = new ValidationFailure();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return failure;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException($"Expected PropertyName token, got {reader.TokenType}.");
            }

            ReadProperty(ref reader, failure, options);
        }

        throw new JsonException("Unexpected end of JSON while reading ValidationFailure.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ValidationFailure value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        var ignoreNull = AotJsonHelpers.ShouldIgnoreNull(options);
        var ignoreDefault = AotJsonHelpers.ShouldIgnoreDefault(options);

        writer.WriteStartObject();
        WriteOptionalString(writer, nameof(ValidationFailure.PropertyName), value.PropertyName, ignoreNull, options);
        WriteOptionalString(writer, nameof(ValidationFailure.ErrorMessage), value.ErrorMessage, ignoreNull, options);
        WriteOptionalObject(writer, nameof(ValidationFailure.AttemptedValue), value.AttemptedValue, ignoreNull, options);
        WriteOptionalObject(writer, nameof(ValidationFailure.CustomState), value.CustomState, ignoreNull, options);

        if (!ignoreDefault || value.Severity != default)
        {
            writer.WriteNumber(AotJsonHelpers.GetPropertyName(nameof(ValidationFailure.Severity), options), (int)value.Severity);
        }

        WriteOptionalString(writer, nameof(ValidationFailure.ErrorCode), value.ErrorCode, ignoreNull, options);
        WriteOptionalPlaceholders(writer, value.FormattedMessagePlaceholderValues, ignoreNull, options);
        writer.WriteEndObject();
    }

    private static void ReadProperty(ref Utf8JsonReader reader, ValidationFailure failure, JsonSerializerOptions options)
    {
        if (AotJsonHelpers.PropertyNameMatches(ref reader, "PropertyName"u8, nameof(ValidationFailure.PropertyName), options))
        {
            ReadNextToken(ref reader);
            failure.PropertyName = reader.TokenType == JsonTokenType.Null ? null! : reader.GetString()!;
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "ErrorMessage"u8, nameof(ValidationFailure.ErrorMessage), options))
        {
            ReadNextToken(ref reader);
            failure.ErrorMessage = reader.TokenType == JsonTokenType.Null ? null! : reader.GetString()!;
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "AttemptedValue"u8, nameof(ValidationFailure.AttemptedValue), options))
        {
            ReadNextToken(ref reader);
            failure.AttemptedValue = AotJsonHelpers.ReadObjectValue(ref reader);
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "CustomState"u8, nameof(ValidationFailure.CustomState), options))
        {
            ReadNextToken(ref reader);
            failure.CustomState = AotJsonHelpers.ReadObjectValue(ref reader);
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "Severity"u8, nameof(ValidationFailure.Severity), options))
        {
            ReadNextToken(ref reader);
            failure.Severity = (Severity)AotJsonHelpers.ReadSeverityInt(ref reader);
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "ErrorCode"u8, nameof(ValidationFailure.ErrorCode), options))
        {
            ReadNextToken(ref reader);
            failure.ErrorCode = reader.TokenType == JsonTokenType.Null ? null : reader.GetString();
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "FormattedMessagePlaceholderValues"u8, nameof(ValidationFailure.FormattedMessagePlaceholderValues), options))
        {
            ReadNextToken(ref reader);
            failure.FormattedMessagePlaceholderValues = AotJsonHelpers.ReadDictionary(ref reader);
        }
        else
        {
            ReadNextToken(ref reader);
            reader.Skip();
        }
    }

    private static void WriteOptionalString(Utf8JsonWriter writer, string name, string? value, bool ignoreNull, JsonSerializerOptions options)
    {
        if (!ignoreNull || value is not null)
        {
            writer.WriteString(AotJsonHelpers.GetPropertyName(name, options), value);
        }
    }

    private static void WriteOptionalObject(Utf8JsonWriter writer, string name, object? value, bool ignoreNull, JsonSerializerOptions options)
    {
        if (!ignoreNull || value is not null)
        {
            writer.WritePropertyName(AotJsonHelpers.GetPropertyName(name, options));
            AotJsonHelpers.WriteObjectValue(writer, value, options);
        }
    }

    private static void WriteOptionalPlaceholders(
        Utf8JsonWriter writer,
        Dictionary<string, object?>? placeholders,
        bool ignoreNull,
        JsonSerializerOptions options)
    {
        if (!ignoreNull || placeholders is not null)
        {
            writer.WritePropertyName(AotJsonHelpers.GetPropertyName(nameof(ValidationFailure.FormattedMessagePlaceholderValues), options));
            if (placeholders is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                AotJsonHelpers.WriteDictionary(writer, placeholders, options);
            }
        }
    }

    private static void ReadNextToken(ref Utf8JsonReader reader)
    {
        if (!reader.Read())
        {
            throw new JsonException("Unexpected end of JSON while reading ValidationFailure property.");
        }
    }
}

/// <summary>
/// AOT-safe, zero-reflection <see cref="JsonConverter{T}"/> for bridge <see cref="ValidationResult"/>.
/// </summary>
public sealed class ValidationResultJsonConverter : JsonConverter<ValidationResult>
{
    private static readonly ValidationFailureJsonConverter FailureConverter = new();

    /// <inheritdoc />
    public override ValidationResult? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject token for ValidationResult, got {reader.TokenType}.");
        }

        var result = new ValidationResult();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return result;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException($"Expected PropertyName token, got {reader.TokenType}.");
            }

            ReadProperty(ref reader, result, options);
        }

        throw new JsonException("Unexpected end of JSON while reading ValidationResult.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ValidationResult value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        var ignoreNull = AotJsonHelpers.ShouldIgnoreNull(options);
        var ignoreDefault = AotJsonHelpers.ShouldIgnoreDefault(options);

        writer.WriteStartObject();

        if (!ignoreDefault || value.IsValid)
        {
            writer.WriteBoolean(AotJsonHelpers.GetPropertyName(nameof(ValidationResult.IsValid), options), value.IsValid);
        }

        writer.WritePropertyName(AotJsonHelpers.GetPropertyName(nameof(ValidationResult.Errors), options));
        writer.WriteStartArray();
        var errors = value.Errors;
        for (var i = 0; i < errors.Count; i++)
        {
            FailureConverter.Write(writer, errors[i], options);
        }

        writer.WriteEndArray();

        if (!ignoreNull || value.RuleSetsExecuted is not null)
        {
            writer.WritePropertyName(AotJsonHelpers.GetPropertyName(nameof(ValidationResult.RuleSetsExecuted), options));
            if (value.RuleSetsExecuted is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                AotJsonHelpers.WriteStringArray(writer, value.RuleSetsExecuted);
            }
        }

        writer.WriteEndObject();
    }

    private static void ReadProperty(ref Utf8JsonReader reader, ValidationResult result, JsonSerializerOptions options)
    {
        if (AotJsonHelpers.PropertyNameMatches(ref reader, "Errors"u8, nameof(ValidationResult.Errors), options))
        {
            ReadNextToken(ref reader);
            result.Errors = ReadErrorsArray(ref reader, options);
        }
        else if (AotJsonHelpers.PropertyNameMatches(ref reader, "RuleSetsExecuted"u8, nameof(ValidationResult.RuleSetsExecuted), options))
        {
            ReadNextToken(ref reader);
            result.RuleSetsExecuted = AotJsonHelpers.ReadStringArray(ref reader);
        }
        else
        {
            ReadNextToken(ref reader);
            reader.Skip();
        }
    }

    private static List<ValidationFailure> ReadErrorsArray(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return [];
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected StartArray token for Errors, got {reader.TokenType}.");
        }

        var errors = new List<ValidationFailure>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray)
            {
                return errors;
            }

            var failure = FailureConverter.Read(ref reader, typeof(ValidationFailure), options);
            if (failure is not null)
            {
                errors.Add(failure);
            }
        }

        throw new JsonException("Unexpected end of JSON while reading Errors array.");
    }

    private static void ReadNextToken(ref Utf8JsonReader reader)
    {
        if (!reader.Read())
        {
            throw new JsonException("Unexpected end of JSON while reading ValidationResult property.");
        }
    }
}
