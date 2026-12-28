using System.Globalization;
using System.Text;

namespace AotValidation.Internal;

/// <summary>
/// Formats validation error message templates with named placeholders and optional format specifiers
/// without using regular expressions. Instantiated lazily only on validation failure paths.
/// </summary>
public class MessageFormatter
{
    /// <summary>
    /// Default placeholder key for the property display name.
    /// </summary>
    public const string PropertyName = "PropertyName";

    /// <summary>
    /// Default placeholder key for the property value.
    /// </summary>
    public const string PropertyValue = "PropertyValue";

    /// <summary>
    /// Default placeholder key for the property path.
    /// </summary>
    public const string PropertyPath = "PropertyPath";

    /// <summary>
    /// Gets the dictionary of placeholder values registered on this formatter.
    /// </summary>
    public Dictionary<string, object?> PlaceholderValues { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Adds a named placeholder value to the message formatter.
    /// </summary>
    /// <param name="name">The placeholder name.</param>
    /// <param name="value">The placeholder value.</param>
    /// <returns>This <see cref="MessageFormatter"/> instance for fluent chaining.</returns>
    public MessageFormatter AppendArgument(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name);
        PlaceholderValues[name] = value;
        return this;
    }

    /// <summary>
    /// Adds the <see cref="PropertyName"/> placeholder value.
    /// </summary>
    /// <param name="name">The property display name.</param>
    /// <returns>This <see cref="MessageFormatter"/> instance for fluent chaining.</returns>
    public MessageFormatter AppendPropertyName(string name)
    {
        return AppendArgument(PropertyName, name);
    }

    /// <summary>
    /// Adds the <see cref="PropertyValue"/> placeholder value.
    /// </summary>
    /// <param name="value">The property value.</param>
    /// <returns>This <see cref="MessageFormatter"/> instance for fluent chaining.</returns>
    public MessageFormatter AppendPropertyValue(object? value)
    {
        return AppendArgument(PropertyValue, value);
    }

    /// <summary>
    /// Substitutes placeholders in <paramref name="messageTemplate"/> using the registered values.
    /// Unknown placeholders are preserved verbatim.
    /// </summary>
    /// <param name="messageTemplate">The message template.</param>
    /// <returns>The formatted message string.</returns>
    public virtual string BuildMessage(string messageTemplate)
    {
        ArgumentNullException.ThrowIfNull(messageTemplate);

        var firstBrace = messageTemplate.IndexOf('{', StringComparison.Ordinal);
        if (firstBrace < 0)
        {
            return messageTemplate;
        }

        var span = messageTemplate.AsSpan();
        var sb = new StringBuilder(messageTemplate.Length + 16);
        var pos = 0;

        while (pos < span.Length)
        {
            var open = span.Slice(pos).IndexOf('{');
            if (open < 0)
            {
                sb.Append(span.Slice(pos));
                break;
            }

            open += pos;
            if (open > pos)
            {
                sb.Append(span.Slice(pos, open - pos));
            }

            var close = span.Slice(open + 1).IndexOf('}');
            if (close < 0)
            {
                sb.Append(span.Slice(open));
                break;
            }

            close += open + 1;

            // Check if there is another '{' before the closing '}'; if so, emit up to that '{' verbatim.
            var inner = span.Slice(open + 1, close - open - 1);
            var nestedOpen = inner.IndexOf('{');
            if (nestedOpen >= 0)
            {
                sb.Append(span.Slice(open, nestedOpen + 1));
                pos = open + nestedOpen + 1;
                continue;
            }

            if (TryResolvePlaceholder(inner, out var formatted))
            {
                sb.Append(formatted);
            }
            else
            {
                sb.Append(span.Slice(open, close - open + 1));
            }

            pos = close + 1;
        }

        return sb.ToString();
    }

    /// <summary>
    /// Clears all registered placeholder values.
    /// </summary>
    public void Reset()
    {
        PlaceholderValues.Clear();
    }

    private bool TryResolvePlaceholder(ReadOnlySpan<char> token, out string formatted)
    {
        formatted = string.Empty;
        if (token.IsEmpty)
        {
            return false;
        }

        ReadOnlySpan<char> keySpan;
        ReadOnlySpan<char> formatSpan;

        var colonIndex = token.IndexOf(':');
        if (colonIndex >= 0)
        {
            keySpan = token.Slice(0, colonIndex);
            formatSpan = token.Slice(colonIndex + 1);
        }
        else
        {
            keySpan = token;
            formatSpan = ReadOnlySpan<char>.Empty;
        }

        if (keySpan.IsEmpty)
        {
            return false;
        }

        if (!TryGetPlaceholderValue(keySpan, out var value))
        {
            return false;
        }

        if (value is null)
        {
            formatted = string.Empty;
            return true;
        }

        if (!formatSpan.IsEmpty)
        {
            if (value is IFormattable formattable)
            {
                formatted = formattable.ToString(formatSpan.ToString(), CultureInfo.CurrentCulture);
                return true;
            }

            formatted = value.ToString() ?? string.Empty;
            return true;
        }

        formatted = value is IFormattable defaultFormattable
            ? defaultFormattable.ToString(null, CultureInfo.CurrentCulture)
            : value.ToString() ?? string.Empty;
        return true;
    }

    private bool TryGetPlaceholderValue(ReadOnlySpan<char> key, out object? value)
    {
#if NET9_0_OR_GREATER
        var lookup = PlaceholderValues.GetAlternateLookup<ReadOnlySpan<char>>();
        return lookup.TryGetValue(key, out value);
#else
        return PlaceholderValues.TryGetValue(key.ToString(), out value);
#endif
    }
}
