using System.Globalization;
using System.Text;

namespace AotValidation.Internal;

/// <summary>
/// Formats validation error messages by substituting named placeholders such as <c>{PropertyName}</c>
/// and custom arguments added via <see cref="AppendArgument(string, object?)"/>.
/// </summary>
public class MessageFormatter
{
    /// <summary>
    /// Default placeholder key for the property name.
    /// </summary>
    public const string PropertyName = "PropertyName";

    /// <summary>
    /// Default placeholder key for the property value.
    /// </summary>
    public const string PropertyValue = "PropertyValue";

    private readonly Dictionary<string, object?> _placeholderValues = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the dictionary of placeholder names and values currently registered on this formatter.
    /// </summary>
    public Dictionary<string, object?> PlaceholderValues => _placeholderValues;

    /// <summary>
    /// Appends a named placeholder value to the message formatter.
    /// </summary>
    /// <param name="name">The placeholder name.</param>
    /// <param name="value">The placeholder value.</param>
    /// <returns>This <see cref="MessageFormatter"/> instance for fluent chaining.</returns>
    public MessageFormatter AppendArgument(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name);
        _placeholderValues[name] = value;
        return this;
    }

    /// <summary>
    /// Appends the property display name placeholder (<c>PropertyName</c>).
    /// </summary>
    /// <param name="name">The property display name.</param>
    /// <returns>This <see cref="MessageFormatter"/> instance for fluent chaining.</returns>
    public MessageFormatter AppendPropertyName(string name)
        => AppendArgument(PropertyName, name);

    /// <summary>
    /// Appends the property value placeholder (<c>PropertyValue</c>).
    /// </summary>
    /// <param name="value">The property value.</param>
    /// <returns>This <see cref="MessageFormatter"/> instance for fluent chaining.</returns>
    public MessageFormatter AppendPropertyValue(object? value)
        => AppendArgument(PropertyValue, value);

    /// <summary>
    /// Builds a formatted message by replacing <c>{Key}</c> and <c>{Key:format}</c> placeholders
    /// with values from <see cref="PlaceholderValues"/>.
    /// </summary>
    /// <param name="messageTemplate">The message template.</param>
    /// <returns>The formatted error message.</returns>
    public string BuildMessage(string messageTemplate)
    {
        ArgumentNullException.ThrowIfNull(messageTemplate);

        if (_placeholderValues.Count == 0 || !messageTemplate.Contains('{', StringComparison.Ordinal))
        {
            return messageTemplate;
        }

        var span = messageTemplate.AsSpan();
        StringBuilder? sb = null;
        var pos = 0;

        while (pos < span.Length)
        {
            var openIdx = span[pos..].IndexOf('{');
            if (openIdx < 0)
            {
                sb?.Append(span[pos..]);
                break;
            }

            var absoluteOpen = pos + openIdx;
            var closeOffset = span[(absoluteOpen + 1)..].IndexOf('}');
            if (closeOffset < 0)
            {
                sb?.Append(span[pos..]);
                break;
            }

            var absoluteClose = absoluteOpen + 1 + closeOffset;
            var token = span[(absoluteOpen + 1)..absoluteClose];
            var colonIdx = token.IndexOf(':');
            var keySpan = colonIdx >= 0 ? token[..colonIdx] : token;
            var formatSpan = colonIdx >= 0 ? token[(colonIdx + 1)..] : default;

            if (TryGetPlaceholderValue(keySpan, out var value))
            {
                sb ??= new StringBuilder(messageTemplate.Length + 16);
                sb.Append(span[pos..absoluteOpen]);
                AppendFormattedValue(sb, value, formatSpan);
            }
            else
            {
                sb?.Append(span[pos..(absoluteClose + 1)]);
            }

            pos = absoluteClose + 1;
        }

        return sb is null ? messageTemplate : sb.ToString();
    }

    internal void Reset()
    {
        _placeholderValues.Clear();
    }

    private bool TryGetPlaceholderValue(ReadOnlySpan<char> keySpan, out object? value)
    {
        if (keySpan.IsEmpty)
        {
            value = null;
            return false;
        }

        return _placeholderValues.TryGetValue(keySpan.ToString(), out value);
    }

    private static void AppendFormattedValue(StringBuilder sb, object? value, ReadOnlySpan<char> format)
    {
        if (value is null)
        {
            return;
        }

        if (!format.IsEmpty && value is IFormattable formattable)
        {
            sb.Append(formattable.ToString(format.ToString(), CultureInfo.CurrentCulture));
            return;
        }

        sb.Append(Convert.ToString(value, CultureInfo.CurrentCulture));
    }
}
