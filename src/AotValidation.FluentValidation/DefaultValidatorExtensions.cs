using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using FluentValidation.Validators;

namespace FluentValidation;

/// <summary>
/// Drop-in FluentValidation-compatible rule builder extension methods for Milestone 1 and Milestone 2 rules.
/// </summary>
public static class DefaultValidatorExtensions
{
    /// <summary>
    /// Ensures the property value is not <see langword="null"/>.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> NotNull<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is <see langword="null"/>.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> Null<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is not empty.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> NotEmpty<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is empty.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> Empty<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Ensures a string property has at least <paramref name="minimumLength"/> characters.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MinimumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, int minimumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(minimumLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has at least a dynamically computed minimum length.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MinimumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> minimumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(minimumLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has at most <paramref name="maximumLength"/> characters.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MaximumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, int maximumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has at most a dynamically computed maximum length.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MaximumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> maximumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(maximumLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a length between <paramref name="min"/> and <paramref name="max"/> characters (inclusive).
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, int min, int max)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(min);
        if (max != -1 && max < min)
        {
            throw new ArgumentOutOfRangeException(nameof(max), "Max should be larger than min.");
        }

        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a length between dynamically computed minimum and maximum bounds (inclusive).
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> min, Func<T, int> max)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(min);
        ArgumentNullException.ThrowIfNull(max);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has an exact length of <paramref name="exactLength"/> characters.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, int exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(exactLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a dynamically computed exact length.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Length<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(exactLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has an exact length of <paramref name="exactLength"/> characters.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> ExactLength<T>(this IRuleBuilder<T, string?> ruleBuilder, int exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(exactLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has a dynamically computed exact length.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> ExactLength<T>(this IRuleBuilder<T, string?> ruleBuilder, Func<T, int> exactLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(exactLength);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures the property value is between <paramref name="from"/> and <paramref name="to"/> (inclusive).
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is between <paramref name="from"/> and <paramref name="to"/> (inclusive) when not null.
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is between <paramref name="from"/> and <paramref name="to"/> (inclusive) using <paramref name="comparer"/>.
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is between <paramref name="from"/> and <paramref name="to"/> (inclusive) using <paramref name="comparer"/> when not null.
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive).
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive) when not null.
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive) using <paramref name="comparer"/>.
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is strictly between <paramref name="from"/> and <paramref name="to"/> (exclusive) using <paramref name="comparer"/> when not null.
    /// </summary>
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

        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a string property is a valid email address.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> EmailAddress<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        EmailValidationMode mode = EmailValidationMode.AspNetCoreCompatible)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = mode;
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property is a valid credit card number.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> CreditCard<T>(this IRuleBuilder<T, string?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property matches the specified regular expression pattern.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        [StringSyntax(StringSyntaxAttribute.Regex)] string expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property matches the specified regular expression pattern with options.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        [StringSyntax(StringSyntaxAttribute.Regex)] string expression,
        RegexOptions options)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = options;
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a string property matches the specified <see cref="Regex"/> instance.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Regex regex)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(regex);
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Ensures a decimal property conforms to the specified precision and scale.
    /// </summary>
    public static IRuleBuilderOptions<T, decimal> PrecisionScale<T>(
        this IRuleBuilder<T, decimal> ruleBuilder,
        int precision,
        int scale,
        bool ignoreTrailingZeros)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ValidatePrecisionScale(precision, scale);
        _ = ignoreTrailingZeros;
        return BridgeRuleBuilderState.Options<T, decimal>();
    }

    /// <summary>
    /// Ensures a nullable decimal property conforms to the specified precision and scale when not null.
    /// </summary>
    public static IRuleBuilderOptions<T, decimal?> PrecisionScale<T>(
        this IRuleBuilder<T, decimal?> ruleBuilder,
        int precision,
        int scale,
        bool ignoreTrailingZeros)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ValidatePrecisionScale(precision, scale);
        _ = ignoreTrailingZeros;
        return BridgeRuleBuilderState.Options<T, decimal?>();
    }

    /// <summary>
    /// Ensures an enum property value is defined in its enum type.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> IsInEnum<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Ensures a string property matches a member name of the specified <paramref name="enumType"/>.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> IsEnumName<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Type enumType,
        bool caseSensitive = true)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(enumType);
        _ = caseSensitive;
        return BridgeRuleBuilderState.Options<T, string?>();
    }

    /// <summary>
    /// Validates the property using a custom predicate.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> Must<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Func<TProperty, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(predicate);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Validates the property using a custom predicate receiving the parent instance and property value.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> Must<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Func<T, TProperty, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(predicate);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>
    /// Defines a custom validation action receiving the property value and <see cref="ValidationContext{T}"/>.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> Custom<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Action<TProperty, ValidationContext<T>> action)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(action);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    private static void ValidatePrecisionScale(int precision, int scale)
    {
        if (scale < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), $"Scale must be a positive integer. [value:{scale}].");
        }

        if (precision < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(precision), $"Precision must be a positive integer. [value:{precision}].");
        }

        if (precision < scale)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), $"Scale must be less than precision. [scale:{scale}, precision:{precision}].");
        }
    }
}
