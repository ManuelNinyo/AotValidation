using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AotValidation.Internal;

internal static class AotJsonHelpers
{
    private const int MaxObjectDepth = 64;

    public static string GetPropertyName(string pascalName, JsonSerializerOptions options) =>
        options.PropertyNamingPolicy?.ConvertName(pascalName) ?? pascalName;

    public static bool PropertyNameMatches(
        ref Utf8JsonReader reader,
        ReadOnlySpan<byte> utf8PascalName,
        string pascalName,
        JsonSerializerOptions options)
    {
        if (options.PropertyNameCaseInsensitive)
        {
            return string.Equals(reader.GetString(), pascalName, StringComparison.OrdinalIgnoreCase);
        }

        if (options.PropertyNamingPolicy is not null)
        {
            var expected = options.PropertyNamingPolicy.ConvertName(pascalName);
            return string.Equals(reader.GetString(), expected, StringComparison.Ordinal);
        }

        return reader.ValueTextEquals(utf8PascalName);
    }

    public static bool ShouldIgnoreNull(JsonSerializerOptions options) =>
        options.DefaultIgnoreCondition is JsonIgnoreCondition.WhenWritingNull or JsonIgnoreCondition.WhenWritingDefault;

    public static bool ShouldIgnoreDefault(JsonSerializerOptions options) =>
        options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;

    public static void WriteObjectValue(Utf8JsonWriter writer, object? value, JsonSerializerOptions options) =>
        WriteObjectValue(writer, value, options, depth: 0);

    private static void WriteObjectValue(Utf8JsonWriter writer, object? value, JsonSerializerOptions options, int depth)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        if (depth >= MaxObjectDepth)
        {
            throw new JsonException($"Maximum serialization depth of {MaxObjectDepth} exceeded while serializing validation metadata.");
        }

        if (TryWritePrimitiveValue(writer, value) || TryWriteTemporalOrSpecialValue(writer, value, options))
        {
            return;
        }

        WriteCollectionOrFallbackValue(writer, value, options, depth);
    }

    private static bool TryWritePrimitiveValue(Utf8JsonWriter writer, object value)
    {
        switch (value)
        {
            case string s:
                writer.WriteStringValue(s);
                return true;
            case bool b:
                writer.WriteBooleanValue(b);
                return true;
            case int i:
                writer.WriteNumberValue(i);
                return true;
            case long l:
                writer.WriteNumberValue(l);
                return true;
            case decimal m:
                writer.WriteNumberValue(m);
                return true;
            case double d:
                WriteFloatingPoint(writer, d);
                return true;
            case float f:
                WriteFloatingPoint(writer, f);
                return true;
            case uint ui:
                writer.WriteNumberValue(ui);
                return true;
            case ulong ul:
                writer.WriteNumberValue(ul);
                return true;
            case short sh:
                writer.WriteNumberValue(sh);
                return true;
            case ushort ush:
                writer.WriteNumberValue(ush);
                return true;
            case byte by:
                writer.WriteNumberValue(by);
                return true;
            case sbyte sb:
                writer.WriteNumberValue(sb);
                return true;
            case char ch:
                writer.WriteStringValue(MemoryMarshal.CreateReadOnlySpan(ref ch, 1));
                return true;
            default:
                return false;
        }
    }

    private static void WriteFloatingPoint(Utf8JsonWriter writer, double value)
    {
        if (double.IsFinite(value))
        {
            writer.WriteNumberValue(value);
        }
        else
        {
            writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static void WriteFloatingPoint(Utf8JsonWriter writer, float value)
    {
        if (float.IsFinite(value))
        {
            writer.WriteNumberValue(value);
        }
        else
        {
            writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static bool TryWriteTemporalOrSpecialValue(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case Guid guid:
                writer.WriteStringValue(guid);
                return true;
            case DateTime dt:
                writer.WriteStringValue(dt);
                return true;
            case DateTimeOffset dto:
                writer.WriteStringValue(dto);
                return true;
            case DateOnly dateOnly:
                writer.WriteStringValue(dateOnly.ToString("O", CultureInfo.InvariantCulture));
                return true;
            case TimeOnly timeOnly:
                writer.WriteStringValue(timeOnly.ToString("O", CultureInfo.InvariantCulture));
                return true;
            case TimeSpan ts:
                writer.WriteStringValue(ts.ToString("c", CultureInfo.InvariantCulture));
                return true;
            case Uri uri:
                writer.WriteStringValue(uri.OriginalString);
                return true;
            case Enum enumValue:
                writer.WriteNumberValue(Convert.ToInt64(enumValue, CultureInfo.InvariantCulture));
                return true;
            case JsonElement jsonElement:
                jsonElement.WriteTo(writer);
                return true;
            case JsonNode jsonNode:
                jsonNode.WriteTo(writer, options);
                return true;
            default:
                return false;
        }
    }

    private static void WriteCollectionOrFallbackValue(Utf8JsonWriter writer, object value, JsonSerializerOptions options, int depth)
    {
        switch (value)
        {
            case IDictionary<string, object?> stringDict:
                writer.WriteStartObject();
                foreach (var kvp in stringDict)
                {
                    writer.WritePropertyName(kvp.Key);
                    WriteObjectValue(writer, kvp.Value, options, depth + 1);
                }

                writer.WriteEndObject();
                return;
            case IEnumerable<string?> stringSequence:
                writer.WriteStartArray();
                foreach (var item in stringSequence)
                {
                    if (item is null)
                    {
                        writer.WriteNullValue();
                    }
                    else
                    {
                        writer.WriteStringValue(item);
                    }
                }

                writer.WriteEndArray();
                return;
            case IEnumerable sequence:
                writer.WriteStartArray();
                foreach (var item in sequence)
                {
                    WriteObjectValue(writer, item, options, depth + 1);
                }

                writer.WriteEndArray();
                return;
            default:
                if (options.TryGetTypeInfo(value.GetType(), out var typeInfo))
                {
                    JsonSerializer.Serialize(writer, value, typeInfo);
                    return;
                }

                writer.WriteStringValue(value.ToString());
                return;
        }
    }

    public static object? ReadObjectValue(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        return JsonElement.ParseValue(ref reader);
    }

    public static void WriteDictionary(
        Utf8JsonWriter writer,
        Dictionary<string, object?> dictionary,
        JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var kvp in dictionary)
        {
            writer.WritePropertyName(kvp.Key);
            WriteObjectValue(writer, kvp.Value, options, depth: 1);
        }

        writer.WriteEndObject();
    }

    public static Dictionary<string, object?>? ReadDictionary(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected StartObject token for dictionary, got {reader.TokenType}.");
        }

        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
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

            var key = reader.GetString() ?? string.Empty;
            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading dictionary value.");
            }

            result[key] = ReadObjectValue(ref reader);
        }

        throw new JsonException("Unexpected end of JSON while reading dictionary.");
    }

    public static string[]? ReadStringArray(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected StartArray token, got {reader.TokenType}.");
        }

        var list = new List<string>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndArray)
            {
                return [.. list];
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                list.Add(reader.GetString() ?? string.Empty);
            }
            else if (reader.TokenType == JsonTokenType.Null)
            {
                list.Add(null!);
            }
            else
            {
                throw new JsonException($"Expected String token in RuleSetsExecuted array, got {reader.TokenType}.");
            }
        }

        throw new JsonException("Unexpected end of JSON while reading string array.");
    }

    public static void WriteStringArray(Utf8JsonWriter writer, string[] values)
    {
        writer.WriteStartArray();
        for (var i = 0; i < values.Length; i++)
        {
            writer.WriteStringValue(values[i]);
        }

        writer.WriteEndArray();
    }

    public static int ReadSeverityInt(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt32();
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var text = reader.GetString();
            if (string.Equals(text, "Error", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(text, "Warning", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(text, "Info", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            throw new JsonException($"Unknown Severity value '{text}'.");
        }

        throw new JsonException($"Expected Number or String token for Severity, got {reader.TokenType}.");
    }
}
