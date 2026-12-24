using System.Collections;

namespace AotValidation.Generator.Models;

/// <summary>
/// An immutable, value-equatable wrapper around an array for incremental Roslyn generator pipelines.
/// </summary>
/// <typeparam name="T">The element type, which must implement <see cref="IEquatable{T}"/>.</typeparam>
internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    public static readonly EquatableArray<T> Empty = new(Array.Empty<T>());

    private readonly T[]? _array;

    public EquatableArray(T[]? array)
    {
        _array = array;
    }

    public int Length => _array?.Length ?? 0;

    public bool IsEmpty => Length == 0;

    public T this[int index] => _array![index];

    public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

    public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !left.Equals(right);

    public bool Equals(EquatableArray<T> other)
    {
        if (ReferenceEquals(_array, other._array))
        {
            return true;
        }

        if (_array is null || other._array is null)
        {
            return Length == other.Length;
        }

        if (_array.Length != other._array.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < _array.Length; i++)
        {
            if (!comparer.Equals(_array[i], other._array[i]))
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode()
    {
        if (_array is null || _array.Length == 0)
        {
            return 0;
        }

        var comparer = EqualityComparer<T>.Default;
        unchecked
        {
            var hash = 17;
            for (var i = 0; i < _array.Length; i++)
            {
                hash = (hash * 31) + comparer.GetHashCode(_array[i]);
            }

            return hash;
        }
    }

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(_array ?? Array.Empty<T>())).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
