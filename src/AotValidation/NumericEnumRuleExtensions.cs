namespace AotValidation;

/// <summary>
/// Fluent validation rule extensions for numeric precision/scale and enum rules compatible with FluentValidation.
/// </summary>
public static class NumericEnumRuleExtensions
{
    /// <summary>
    /// Ensures the decimal property has no more than <paramref name="precision"/> total digits and <paramref name="scale"/> decimal places.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="precision">The maximum total number of digits.</param>
    /// <param name="scale">The maximum number of decimal places.</param>
    /// <param name="ignoreTrailingZeros">Whether trailing fractional zeros should be ignored.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, decimal> PrecisionScale<T>(
        this IRuleBuilder<T, decimal> ruleBuilder,
        int precision,
        int scale,
        bool ignoreTrailingZeros)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ValidatePrecisionScaleArguments(precision, scale);
        _ = ignoreTrailingZeros;
        return RuleBuilderState.Instance<T, decimal>();
    }

    /// <summary>
    /// Ensures the nullable decimal property, when not null, has no more than <paramref name="precision"/> total digits and <paramref name="scale"/> decimal places.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="precision">The maximum total number of digits.</param>
    /// <param name="scale">The maximum number of decimal places.</param>
    /// <param name="ignoreTrailingZeros">Whether trailing fractional zeros should be ignored.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, decimal?> PrecisionScale<T>(
        this IRuleBuilder<T, decimal?> ruleBuilder,
        int precision,
        int scale,
        bool ignoreTrailingZeros)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ValidatePrecisionScaleArguments(precision, scale);
        _ = ignoreTrailingZeros;
        return RuleBuilderState.Instance<T, decimal?>();
    }

    /// <summary>
    /// Ensures the enum (or nullable enum) property value is defined in its enum type.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The enum or nullable enum property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> IsInEnum<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the string property matches the name of a member defined in <paramref name="enumType"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="enumType">The enum <see cref="Type"/> whose member names are allowed.</param>
    /// <param name="caseSensitive">Whether matching should be case-sensitive. Defaults to <see langword="true"/>.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> IsEnumName<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Type enumType,
        bool caseSensitive = true)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(enumType);
        if (!enumType.IsEnum)
        {
            throw new ArgumentOutOfRangeException(
                nameof(enumType),
                $"The type '{enumType.Name}' is not an enum and can't be used with IsEnumName.");
        }

        _ = caseSensitive;
        return RuleBuilderState.Instance<T, string?>();
    }

    private static void ValidatePrecisionScaleArguments(int precision, int scale)
    {
        if (scale < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scale),
                $"Scale must be a positive integer. [value:{scale}].");
        }

        if (precision < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(precision),
                $"Precision must be a positive integer. [value:{precision}].");
        }

        if (precision < scale)
        {
            throw new ArgumentOutOfRangeException(
                nameof(precision),
                $"Scale must be less than precision. [scale:{scale}, precision:{precision}].");
        }
    }
}
