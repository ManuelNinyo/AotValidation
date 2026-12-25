using System.Runtime.CompilerServices;

namespace AotValidation.Internal;

/// <summary>
/// AOT-safe, zero-boxing helper routines for length and range validation rules invoked by generated interceptor code.
/// </summary>
public static class RangeValidationHelpers
{
    /// <summary>
    /// Checks whether a string fails a <c>Length(min, max)</c> constraint (null strings pass).
    /// </summary>
    /// <param name="value">The string value to check.</param>
    /// <param name="minLength">The inclusive minimum length.</param>
    /// <param name="maxLength">The inclusive maximum length, or <c>-1</c> for unbounded.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> violates the constraint; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsLength(string? value, int minLength, int maxLength)
    {
        if (value is null)
        {
            return false;
        }

        var length = value.AsSpan().Length;
        return length < minLength || (maxLength != -1 && length > maxLength);
    }

    /// <summary>
    /// Checks whether a string fails a <c>MinimumLength</c> constraint (null strings pass).
    /// </summary>
    /// <param name="value">The string value to check.</param>
    /// <param name="minLength">The inclusive minimum length.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> violates the constraint; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsMinimumLength(string? value, int minLength)
    {
        return value is not null && value.AsSpan().Length < minLength;
    }

    /// <summary>
    /// Checks whether a string fails a <c>MaximumLength</c> constraint (null strings pass).
    /// </summary>
    /// <param name="value">The string value to check.</param>
    /// <param name="maxLength">The inclusive maximum length.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> violates the constraint; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsMaximumLength(string? value, int maxLength)
    {
        return value is not null && value.AsSpan().Length > maxLength;
    }

    /// <summary>
    /// Checks whether a string fails an <c>ExactLength</c> / <c>Length(exactLength)</c> constraint (null strings pass).
    /// </summary>
    /// <param name="value">The string value to check.</param>
    /// <param name="exactLength">The exact required length.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> violates the constraint; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExactLength(string? value, int exactLength)
    {
        return value is not null && value.AsSpan().Length != exactLength;
    }

    /// <summary>
    /// Checks whether a non-nullable comparable value type fails an inclusive range check without boxing.
    /// </summary>
    /// <typeparam name="T">The comparable value type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is outside [<paramref name="from"/>, <paramref name="to"/>]; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsInclusiveBetween<T>(T value, T from, T to)
        where T : struct, IComparable<T>
    {
        return value.CompareTo(from) < 0 || value.CompareTo(to) > 0;
    }

    /// <summary>
    /// Checks whether a nullable comparable value type fails an inclusive range check without boxing (null passes).
    /// </summary>
    /// <typeparam name="T">The underlying comparable value type.</typeparam>
    /// <param name="value">The nullable value to check.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> has a value outside [<paramref name="from"/>, <paramref name="to"/>]; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsInclusiveBetween<T>(T? value, T from, T to)
        where T : struct, IComparable<T>
    {
        if (!value.HasValue)
        {
            return false;
        }

        var v = value.GetValueOrDefault();
        return v.CompareTo(from) < 0 || v.CompareTo(to) > 0;
    }

    /// <summary>
    /// Checks whether a comparable reference type fails an inclusive range check (null passes).
    /// </summary>
    /// <typeparam name="T">The comparable reference type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is non-null and outside [<paramref name="from"/>, <paramref name="to"/>]; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsInclusiveBetweenRef<T>(T? value, T from, T to)
        where T : class, IComparable<T>
    {
        return value is not null && (value.CompareTo(from) < 0 || value.CompareTo(to) > 0);
    }

    /// <summary>
    /// Checks whether a non-nullable value type fails an inclusive range check using <paramref name="comparer"/> without boxing.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="comparer">The comparer to use.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is outside [<paramref name="from"/>, <paramref name="to"/>]; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsInclusiveBetweenWithComparer<T>(T value, T from, T to, IComparer<T> comparer)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(comparer);
        return comparer.Compare(value, from) < 0 || comparer.Compare(value, to) > 0;
    }

    /// <summary>
    /// Checks whether a nullable value type fails an inclusive range check using <paramref name="comparer"/> without boxing (null passes).
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="value">The nullable value to check.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="comparer">The comparer to use.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> has a value outside [<paramref name="from"/>, <paramref name="to"/>]; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsInclusiveBetweenWithComparer<T>(T? value, T from, T to, IComparer<T> comparer)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(comparer);
        if (!value.HasValue)
        {
            return false;
        }

        var v = value.GetValueOrDefault();
        return comparer.Compare(v, from) < 0 || comparer.Compare(v, to) > 0;
    }

    /// <summary>
    /// Checks whether a reference type fails an inclusive range check using <paramref name="comparer"/> (null passes).
    /// </summary>
    /// <typeparam name="T">The reference type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="comparer">The comparer to use.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is non-null and outside [<paramref name="from"/>, <paramref name="to"/>]; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsInclusiveBetweenRefWithComparer<T>(T? value, T from, T to, IComparer<T> comparer)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(comparer);
        return value is not null && (comparer.Compare(value, from) < 0 || comparer.Compare(value, to) > 0);
    }

    /// <summary>
    /// Checks whether a non-nullable comparable value type fails an exclusive range check without boxing.
    /// </summary>
    /// <typeparam name="T">The comparable value type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is not strictly within (<paramref name="from"/>, <paramref name="to"/>); otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExclusiveBetween<T>(T value, T from, T to)
        where T : struct, IComparable<T>
    {
        return value.CompareTo(from) <= 0 || value.CompareTo(to) >= 0;
    }

    /// <summary>
    /// Checks whether a nullable comparable value type fails an exclusive range check without boxing (null passes).
    /// </summary>
    /// <typeparam name="T">The underlying comparable value type.</typeparam>
    /// <param name="value">The nullable value to check.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> has a value not strictly within (<paramref name="from"/>, <paramref name="to"/>); otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExclusiveBetween<T>(T? value, T from, T to)
        where T : struct, IComparable<T>
    {
        if (!value.HasValue)
        {
            return false;
        }

        var v = value.GetValueOrDefault();
        return v.CompareTo(from) <= 0 || v.CompareTo(to) >= 0;
    }

    /// <summary>
    /// Checks whether a comparable reference type fails an exclusive range check (null passes).
    /// </summary>
    /// <typeparam name="T">The comparable reference type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is non-null and not strictly within (<paramref name="from"/>, <paramref name="to"/>); otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExclusiveBetweenRef<T>(T? value, T from, T to)
        where T : class, IComparable<T>
    {
        return value is not null && (value.CompareTo(from) <= 0 || value.CompareTo(to) >= 0);
    }

    /// <summary>
    /// Checks whether a non-nullable value type fails an exclusive range check using <paramref name="comparer"/> without boxing.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="comparer">The comparer to use.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is not strictly within (<paramref name="from"/>, <paramref name="to"/>); otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExclusiveBetweenWithComparer<T>(T value, T from, T to, IComparer<T> comparer)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(comparer);
        return comparer.Compare(value, from) <= 0 || comparer.Compare(value, to) >= 0;
    }

    /// <summary>
    /// Checks whether a nullable value type fails an exclusive range check using <paramref name="comparer"/> without boxing (null passes).
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="value">The nullable value to check.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="comparer">The comparer to use.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> has a value not strictly within (<paramref name="from"/>, <paramref name="to"/>); otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExclusiveBetweenWithComparer<T>(T? value, T from, T to, IComparer<T> comparer)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(comparer);
        if (!value.HasValue)
        {
            return false;
        }

        var v = value.GetValueOrDefault();
        return comparer.Compare(v, from) <= 0 || comparer.Compare(v, to) >= 0;
    }

    /// <summary>
    /// Checks whether a reference type fails an exclusive range check using <paramref name="comparer"/> (null passes).
    /// </summary>
    /// <typeparam name="T">The reference type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="comparer">The comparer to use.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is non-null and not strictly within (<paramref name="from"/>, <paramref name="to"/>); otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsExclusiveBetweenRefWithComparer<T>(T? value, T from, T to, IComparer<T> comparer)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(comparer);
        return value is not null && (comparer.Compare(value, from) <= 0 || comparer.Compare(value, to) >= 0);
    }
}
