using System.Collections;

namespace AotValidation.Generator.Models;

internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    public static readonly EquatableArray<T> Empty = new(Array.Empty<T>());

    private readonly T[]? _array;

    public EquatableArray(T[] array)
    {
        _array = array;
    }

    public int Length => _array?.Length ?? 0;

    public T this[int index] => _array![index];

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

        for (var i = 0; i < _array.Length; i++)
        {
            if (!_array[i].Equals(other._array[i]))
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

        unchecked
        {
            var hash = 17;
            for (var i = 0; i < _array.Length; i++)
            {
                hash = (hash * 31) + _array[i].GetHashCode();
            }

            return hash;
        }
    }

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(_array ?? Array.Empty<T>())).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal enum RuleKind
{
    NotNull,
    NotEmpty,
    MinimumLength,
    MaximumLength,
    Equal,
    NotEqual,
    GreaterThan,
    GreaterThanOrEqualTo,
    LessThan,
    LessThanOrEqualTo,
}

internal sealed record RuleCallModel(RuleKind Kind, int Argument, ComparisonRuleModel? Comparison = null);

internal sealed record PropertyRuleModel(
    string PropertyName,
    bool IsString,
    EquatableArray<RuleCallModel> Rules);

internal sealed record ValidatorModel(
    string FullyQualifiedName,
    string SafeIdentifier,
    string TargetTypeFullyQualifiedName,
    bool IsBridge,
    EquatableArray<PropertyRuleModel> PropertyRules);

internal sealed record InterceptorSiteModel(
    string ValidatorFullyQualifiedName,
    string TargetTypeFullyQualifiedName,
    bool IsBridge,
    int Version,
    string Data);
