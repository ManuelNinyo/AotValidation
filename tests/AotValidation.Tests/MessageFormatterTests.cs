using System.Globalization;
using AotValidation.Internal;
using Xunit;

namespace AotValidation.Tests;

public sealed class MessageFormatterTests : IDisposable
{
    private readonly CultureInfo _originalCulture;
    private readonly CultureInfo _originalUiCulture;
    private readonly MessageFormatter _formatter;

    public MessageFormatterTests()
    {
        _originalCulture = CultureInfo.CurrentCulture;
        _originalUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        _formatter = new MessageFormatter();
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _originalCulture;
        CultureInfo.CurrentUICulture = _originalUiCulture;
    }

    [Fact]
    public void Adds_value_to_message()
    {
        var result = _formatter
            .AppendArgument("foo", "bar")
            .BuildMessage("{foo}");

        Assert.Equal("bar", result);
    }

    [Fact]
    public void Adds_PropertyName_to_message()
    {
        var result = _formatter
            .AppendPropertyName("foo")
            .BuildMessage("{PropertyName}");

        Assert.Equal("foo", result);
    }

    [Fact]
    public void Format_property_value()
    {
        var result = _formatter
            .AppendPropertyValue(123.45)
            .BuildMessage("{PropertyValue:#.#}");

        Assert.Equal("123.5", result);
    }

    [Fact]
    public void Understands_numeric_formats()
    {
        var result = _formatter
            .AppendArgument("d", 123)
            .AppendArgument("e", 1052.0329112756)
            .AppendArgument("c", -123.456789)
            .AppendArgument("f", 1234.567)
            .AppendArgument("p", 0.912)
            .BuildMessage("{c:c3} {c:c4} {f:f} {p:p} {d:d} {e:e} {e:e2} {d:0000}");

        var expected = string.Create(
            CultureInfo.CurrentCulture,
            $"{-123.456789:c3} {-123.456789:c4} {1234.567:f} {0.912:p} {123:d} {1052.0329112756:e} {1052.0329112756:e2} {123:0000}");
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Understands_date_formats()
    {
        var now = new DateTime(2025, 3, 15, 14, 30, 0, DateTimeKind.Unspecified);
        var result = _formatter
            .AppendArgument("now", now)
            .BuildMessage("{now:g} {now:MM-dd-yy} {now:f}");

        var expected = string.Create(CultureInfo.CurrentCulture, $"{now:g} {now:MM-dd-yy} {now:f}");
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Should_ignore_unknown_parameters()
    {
        var now = new DateTime(2025, 3, 15, 14, 30, 0, DateTimeKind.Unspecified);
        var result = _formatter
            .AppendArgument("foo", now)
            .BuildMessage("{foo:g} {unknown} {unknown:format}");

        Assert.Equal($"{now.ToString("g", CultureInfo.CurrentCulture)} {{unknown}} {{unknown:format}}", result);
    }

    [Fact]
    public void Should_ignore_unknown_numbered_parameters()
    {
        var now = new DateTime(2018, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var result = _formatter
            .AppendArgument("foo", now)
            .BuildMessage("{foo:yyyy-MM-dd} {0}");

        Assert.Equal("2018-02-01 {0}", result);
    }

    [Fact]
    public void Replaces_null_value_with_empty_string()
    {
        var result = _formatter
            .AppendPropertyValue(null)
            .BuildMessage("Was '{PropertyValue}'");

        Assert.Equal("Was ''", result);
    }

    [Fact]
    public void Template_without_braces_returns_same_string_without_allocation()
    {
        const string literal = "Plain static error message.";
        var result = _formatter.BuildMessage(literal);
        Assert.Same(literal, result);
    }

    [Fact]
    public void Reset_clears_placeholder_values()
    {
        _formatter.AppendArgument("foo", "bar");
        Assert.Single(_formatter.PlaceholderValues);

        _formatter.Reset();
        Assert.Empty(_formatter.PlaceholderValues);
        Assert.Equal("{foo}", _formatter.BuildMessage("{foo}"));
    }
}
