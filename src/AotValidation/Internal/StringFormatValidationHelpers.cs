using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace AotValidation.Internal;

/// <summary>
/// Zero-allocation, Native AOT-safe helper routines for string format and regex validators.
/// </summary>
public static partial class StringFormatValidationHelpers
{
    private static readonly SearchValues<char> CreditCardAllowedChars = SearchValues.Create("0123456789- ");

    private static readonly TimeSpan DefaultRegexTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails ASP.NET Core compatible email validation.
    /// Null values are valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsAspNetCoreEmail(string? value)
    {
        if (value is null)
        {
            return false;
        }

        var span = value.AsSpan();
        var index = span.IndexOf('@');
        return index <= 0 ||
            index == span.Length - 1 ||
            index != span.LastIndexOf('@');
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails legacy .NET 4.x regex email validation.
    /// Null values are valid.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsNet4xEmail(string? value)
    {
        if (value is null)
        {
            return false;
        }

        return !Net4xEmailRegex().IsMatch(value.AsSpan());
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails Luhn credit card checksum validation.
    /// Null values are valid; dashes and spaces are ignored.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsCreditCard(string? value)
    {
        if (value is null)
        {
            return false;
        }

        var span = value.AsSpan();
        if (span.IndexOfAnyExcept(CreditCardAllowedChars) >= 0)
        {
            return true;
        }

        var checksum = 0;
        var evenDigit = false;
        for (var i = span.Length - 1; i >= 0; i--)
        {
            var c = span[i];
            if (c is '-' or ' ')
            {
                continue;
            }

            var digit = c - '0';
            if (evenDigit)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            checksum += digit;
            evenDigit = !evenDigit;
        }

        return checksum % 10 != 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> is non-null and does not match <paramref name="regex"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsRegex(string? value, Regex? regex)
    {
        return value is not null && regex is not null && !regex.IsMatch(value.AsSpan());
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> is non-null and does not match the dynamic <paramref name="pattern"/>.
    /// </summary>
    public static bool FailsDynamicRegex(string? value, string? pattern, RegexOptions options)
    {
        if (value is null || pattern is null)
        {
            return false;
        }

        return !Regex.IsMatch(value.AsSpan(), pattern, options, DefaultRegexTimeout);
    }

    [GeneratedRegex(
        @"^((([a-z]|\d|[!#\$%&'\*\+\-\/=\?\^_`{\|}~]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])+(\.([a-z]|\d|[!#\$%&'\*\+\-\/=\?\^_`{\|}~]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])+)*)|((\x22)((((\x20|\x09)*(\x0d\x0a))?(\x20|\x09)+)?(([\x01-\x08\x0b\x0c\x0e-\x1f\x7f]|\x21|[\x23-\x5b]|[\x5d-\x7e]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])|(\\([\x01-\x09\x0b\x0c\x0d-\x7f]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF]))))*(((\x20|\x09)*(\x0d\x0a))?(\x20|\x09)+)?(\x22)))@((([a-z]|\d|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])|(([a-z]|\d|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])([a-z]|\d|-||_|~|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])*([a-z]|\d|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])))\.)+(([a-z]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])+|(([a-z]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])+([a-z]+|\d|-|\.{0,1}|_|~|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])?([a-z]|[\u00A0-\uD7FF\uF900-\uFDCF\uFDF0-\uFFEF])))$",
        RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 2000)]
    private static partial Regex Net4xEmailRegex();
}
