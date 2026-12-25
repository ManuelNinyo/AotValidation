#pragma warning disable MA0048 // Partial class split across rule category files.
namespace AotValidation;

public static partial class DefaultValidatorExtensions
{
    /// <summary>
    /// Ensures a string property has a length between <paramref name="min"/> and <paramref name="max"/> characters (inclusive).
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="min">The minimum allowed length.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, int min, int max)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(min);
        if (max != -1 && max < min)
        {
            throw new ArgumentOutOfRangeException(nameof(max), "Max should be larger than min.");
        }

        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a length between dynamically computed minimum and maximum bounds (inclusive).
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="min">A function returning the minimum allowed length.</param>
    /// <param name="max">A function returning the maximum allowed length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> min, Func<T, int> max)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(min);
        ArgumentNullException.ThrowIfNull(max);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has an exact length of <paramref name="exactLength"/> characters.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="exactLength">The exact required length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, int exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(exactLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a dynamically computed exact length.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="exactLength">A function returning the exact required length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(exactLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has an exact length of <paramref name="exactLength"/> characters.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="exactLength">The exact required length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> ExactLength<T>(this IRuleBuilder<T, string?> ruleBuilder, int exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(exactLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a dynamically computed exact length.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="exactLength">A function returning the exact required length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> ExactLength<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(exactLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has at least a dynamically computed minimum length.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="minimumLength">A function returning the minimum allowed length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> MinimumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> minimumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(minimumLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has at most a dynamically computed maximum length.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="maximumLength">A function returning the maximum allowed length.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string?> MaximumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> maximumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(maximumLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the property value is between <paramref name="from"/> and <paramref name="to"/> (inclusive).
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> InclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to)
        where TProperty : IComparable<TProperty>
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        if (Comparer<TProperty>.Default.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is between <paramref name="from"/> and <paramref name="to"/> (inclusive) when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> InclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to)
        where TProperty : struct, IComparable<TProperty>
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        if (Comparer<TProperty>.Default.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is between <paramref name="from"/> and <paramref name="to"/> (inclusive) using <paramref name="comparer"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="comparer">The comparer used to evaluate bounds.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> InclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to,
        IComparer<TProperty> comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(comparer);
        if (comparer.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is between <paramref name="from"/> and <paramref name="to"/> (inclusive) using <paramref name="comparer"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="comparer">The comparer used to evaluate bounds.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> InclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to,
        IComparer<TProperty> comparer)
        where TProperty : struct
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(comparer);
        if (comparer.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive).
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> ExclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to)
        where TProperty : IComparable<TProperty>
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        if (Comparer<TProperty>.Default.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive) when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> ExclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to)
        where TProperty : struct, IComparable<TProperty>
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        if (Comparer<TProperty>.Default.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive) using <paramref name="comparer"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="comparer">The comparer used to evaluate bounds.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> ExclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to,
        IComparer<TProperty> comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(comparer);
        if (comparer.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive) using <paramref name="comparer"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="comparer">The comparer used to evaluate bounds.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> ExclusiveBetween<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty from,
        TProperty to,
        IComparer<TProperty> comparer)
        where TProperty : struct
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(comparer);
        if (comparer.Compare(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(to), "To should be larger than from.");
        }

        return RuleBuilderState.Instance<T, TProperty?>();
    }
}
