using System.Collections;
using System.Runtime.CompilerServices;

namespace AotValidation.Internal;

/// <summary>
/// AOT-safe, zero-boxing helper routines for nullability and emptiness validation rules invoked by generated interceptor code.
/// </summary>
public static class NullabilityValidationHelpers
{
    /// <summary>
    /// Checks whether a string is null, empty, or contains only whitespace using spans.
    /// </summary>
    /// <param name="value">The string value to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null, empty, or whitespace; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNullOrWhiteSpace(string? value)
    {
        return value is null || value.AsSpan().IsWhiteSpace();
    }

    /// <summary>
    /// Checks whether a non-nullable value type equals its default value without boxing.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> equals <c>default(T)</c>; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsDefaultValue<T>(T value)
        where T : struct
    {
        return EqualityComparer<T>.Default.Equals(value, default);
    }

    /// <summary>
    /// Checks whether an array is null or has zero elements.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="value">The array to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyArray<T>(T[]? value)
    {
        return value is null || value.Length == 0;
    }

    /// <summary>
    /// Checks whether a <see cref="List{T}"/> is null or has zero elements.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="value">The list to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyList<T>(List<T>? value)
    {
        return value is null || value.Count == 0;
    }

    /// <summary>
    /// Checks whether an <see cref="ICollection{T}"/> is null or has zero elements.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="value">The collection to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyCollection<T>(ICollection<T>? value)
    {
        return value is null || value.Count == 0;
    }

    /// <summary>
    /// Checks whether an <see cref="IReadOnlyCollection{T}"/> is null or has zero elements.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="value">The read-only collection to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyReadOnlyCollection<T>(IReadOnlyCollection<T>? value)
    {
        return value is null || value.Count == 0;
    }

    /// <summary>
    /// Checks whether a non-generic <see cref="ICollection"/> is null or has zero elements.
    /// </summary>
    /// <param name="value">The collection to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyNonGenericCollection(ICollection? value)
    {
        return value is null || value.Count == 0;
    }

    /// <summary>
    /// Checks whether an <see cref="IEnumerable{T}"/> is null or yields no elements, fast-pathing collection types without allocating an enumerator.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="value">The sequence to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyEnumerable<T>(IEnumerable<T>? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is ICollection<T> genericCollection)
        {
            return genericCollection.Count == 0;
        }

        if (value is IReadOnlyCollection<T> readOnlyCollection)
        {
            return readOnlyCollection.Count == 0;
        }

        if (value is ICollection nonGenericCollection)
        {
            return nonGenericCollection.Count == 0;
        }

        using var enumerator = value.GetEnumerator();
        return !enumerator.MoveNext();
    }

    /// <summary>
    /// Checks whether a non-generic <see cref="IEnumerable"/> is null or yields no elements, fast-pathing <see cref="ICollection"/> instances.
    /// </summary>
    /// <param name="value">The sequence to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null or empty; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyNonGenericEnumerable(IEnumerable? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is ICollection collection)
        {
            return collection.Count == 0;
        }

        var enumerator = value.GetEnumerator();
        try
        {
            return !enumerator.MoveNext();
        }
        finally
        {
            if (enumerator is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }

    /// <summary>
    /// Checks whether an untyped <see cref="object"/> value is empty according to FluentValidation semantics.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is null, whitespace string, or an empty collection/sequence; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmptyObject(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is string s)
        {
            return s.AsSpan().IsWhiteSpace();
        }

        if (value is ICollection collection)
        {
            return collection.Count == 0;
        }

        if (value is IEnumerable enumerable)
        {
            return IsEmptyNonGenericEnumerable(enumerable);
        }

        return false;
    }
}
