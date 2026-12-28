using System.Runtime.CompilerServices;

namespace AotValidation.Internal;

/// <summary>
/// Zero-allocation, Native AOT-safe helper routines for numeric precision/scale validation.
/// </summary>
public static class NumericEnumValidationHelpers
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> exceeds the allowed <paramref name="precision"/> or <paramref name="scale"/>,
    /// outputting the formatted digit and decimal counts matching FluentValidation's <c>ScalePrecisionValidator</c>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsPrecisionScale(
        decimal value,
        int precision,
        int scale,
        bool ignoreTrailingZeros,
        out int printedPrecision,
        out int printedScale)
    {
        Span<int> bits = stackalloc int[4];
        _ = decimal.GetBits(value, bits);
        var actualScale = (bits[3] >> 16) & 0x7F;
        var mantissa = ((UInt128)(uint)bits[2] << 64) | ((UInt128)(uint)bits[1] << 32) | (uint)bits[0];

        if (ignoreTrailingZeros)
        {
            while (actualScale > 0 && mantissa % 10 == 0)
            {
                mantissa /= 10;
                actualScale--;
            }
        }

        var mantissaDigits = 0;
        var temp = mantissa;
        while (temp > 0)
        {
            temp /= 10;
            mantissaDigits++;
        }

        var actualIntegerDigits = mantissaDigits > actualScale ? mantissaDigits - actualScale : 0;
        var expectedIntegerDigits = precision - scale;

        if (actualScale <= scale && actualIntegerDigits <= expectedIntegerDigits)
        {
            printedPrecision = 0;
            printedScale = 0;
            return false;
        }

        printedScale = Math.Max(actualScale, scale);
        printedPrecision = Math.Max(actualIntegerDigits, 1) + printedScale;
        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> is non-null and exceeds the allowed <paramref name="precision"/> or <paramref name="scale"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsPrecisionScale(
        decimal? value,
        int precision,
        int scale,
        bool ignoreTrailingZeros,
        out int printedPrecision,
        out int printedScale)
    {
        if (!value.HasValue)
        {
            printedPrecision = 0;
            printedScale = 0;
            return false;
        }

        return FailsPrecisionScale(
            value.GetValueOrDefault(),
            precision,
            scale,
            ignoreTrailingZeros,
            out printedPrecision,
            out printedScale);
    }
}
