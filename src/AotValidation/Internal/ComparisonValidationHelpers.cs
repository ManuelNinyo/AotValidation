using System.Runtime.CompilerServices;

namespace AotValidation.Internal;

/// <summary>
/// Zero-boxing, AOT-safe equality and ordered comparison helpers invoked by generated interceptor code.
/// </summary>
public static class ComparisonValidationHelpers
{
    /// <summary>
    /// Compares two values for equality using <see cref="EqualityComparer{T}.Default"/> without boxing value types.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AreEqual<T>(T value, T valueToCompare)
    {
        return EqualityComparer<T>.Default.Equals(value, valueToCompare);
    }

    /// <summary>
    /// Compares two values for equality using the specified <paramref name="comparer"/>,
    /// falling back to <see cref="EqualityComparer{T}.Default"/> when <paramref name="comparer"/> is null.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AreEqual<T>(T value, T valueToCompare, IEqualityComparer<T>? comparer)
    {
        return comparer is not null
            ? comparer.Equals(value, valueToCompare)
            : EqualityComparer<T>.Default.Equals(value, valueToCompare);
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails a greater-than check against <paramref name="valueToCompare"/>.
    /// Null property values pass; non-null property values compared against null fail.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThan<T>(T? value, T? valueToCompare)
        where T : IComparable<T>?
    {
        if (value is null)
        {
            return false;
        }

        if (valueToCompare is null)
        {
            return true;
        }

        return value.CompareTo(valueToCompare) <= 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a greater-than check against a non-nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThan<T>(T? value, T valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && value.GetValueOrDefault().CompareTo(valueToCompare) <= 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a non-nullable value-type fails a greater-than check against a nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThan<T>(T value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return !valueToCompare.HasValue || value.CompareTo(valueToCompare.GetValueOrDefault()) <= 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a greater-than check against another nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThanNullable<T>(T? value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && (!valueToCompare.HasValue || value.GetValueOrDefault().CompareTo(valueToCompare.GetValueOrDefault()) <= 0);
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails a greater-than-or-equal-to check against <paramref name="valueToCompare"/>.
    /// Null property values pass; non-null property values compared against null fail.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThanOrEqualTo<T>(T? value, T? valueToCompare)
        where T : IComparable<T>?
    {
        if (value is null)
        {
            return false;
        }

        if (valueToCompare is null)
        {
            return true;
        }

        return value.CompareTo(valueToCompare) < 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a greater-than-or-equal-to check against a non-nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThanOrEqualTo<T>(T? value, T valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && value.GetValueOrDefault().CompareTo(valueToCompare) < 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a non-nullable value-type fails a greater-than-or-equal-to check against a nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThanOrEqualTo<T>(T value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return !valueToCompare.HasValue || value.CompareTo(valueToCompare.GetValueOrDefault()) < 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a greater-than-or-equal-to check against another nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsGreaterThanOrEqualToNullable<T>(T? value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && (!valueToCompare.HasValue || value.GetValueOrDefault().CompareTo(valueToCompare.GetValueOrDefault()) < 0);
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails a less-than check against <paramref name="valueToCompare"/>.
    /// Null property values pass; non-null property values compared against null fail.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThan<T>(T? value, T? valueToCompare)
        where T : IComparable<T>?
    {
        if (value is null)
        {
            return false;
        }

        if (valueToCompare is null)
        {
            return true;
        }

        return value.CompareTo(valueToCompare) >= 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a less-than check against a non-nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThan<T>(T? value, T valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && value.GetValueOrDefault().CompareTo(valueToCompare) >= 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a non-nullable value-type fails a less-than check against a nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThan<T>(T value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return !valueToCompare.HasValue || value.CompareTo(valueToCompare.GetValueOrDefault()) >= 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a less-than check against another nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThanNullable<T>(T? value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && (!valueToCompare.HasValue || value.GetValueOrDefault().CompareTo(valueToCompare.GetValueOrDefault()) >= 0);
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> fails a less-than-or-equal-to check against <paramref name="valueToCompare"/>.
    /// Null property values pass; non-null property values compared against null fail.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThanOrEqualTo<T>(T? value, T? valueToCompare)
        where T : IComparable<T>?
    {
        if (value is null)
        {
            return false;
        }

        if (valueToCompare is null)
        {
            return true;
        }

        return value.CompareTo(valueToCompare) > 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a less-than-or-equal-to check against a non-nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThanOrEqualTo<T>(T? value, T valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && value.GetValueOrDefault().CompareTo(valueToCompare) > 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a non-nullable value-type fails a less-than-or-equal-to check against a nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThanOrEqualTo<T>(T value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return !valueToCompare.HasValue || value.CompareTo(valueToCompare.GetValueOrDefault()) > 0;
    }

    /// <summary>
    /// Returns <see langword="true"/> when a nullable value-type fails a less-than-or-equal-to check against another nullable value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLessThanOrEqualToNullable<T>(T? value, T? valueToCompare)
        where T : struct, IComparable<T>
    {
        return value.HasValue && (!valueToCompare.HasValue || value.GetValueOrDefault().CompareTo(valueToCompare.GetValueOrDefault()) > 0);
    }
}
