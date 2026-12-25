using System.Linq.Expressions;

namespace AotValidation;

/// <summary>
/// Fluent validation rule extensions for equality and comparison rules compatible with FluentValidation.
/// </summary>
public static class ComparisonRuleExtensions
{
    /// <summary>
    /// Ensures the property value is equal to <paramref name="toCompare"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="toCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is equal to <paramref name="toCompare"/> using an optional <paramref name="comparer"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="toCompare">The value to compare against.</param>
    /// <param name="comparer">An optional equality comparer.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        _ = comparer;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is equal to the value of the property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is equal to the value of the property selected by <paramref name="expression"/>
    /// using an optional <paramref name="comparer"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <param name="comparer">An optional equality comparer.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = comparer;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is not equal to <paramref name="toCompare"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="toCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is not equal to <paramref name="toCompare"/> using an optional <paramref name="comparer"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="toCompare">The value to compare against.</param>
    /// <param name="comparer">An optional equality comparer.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        _ = comparer;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is not equal to the value of the property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is not equal to the value of the property selected by <paramref name="expression"/>
    /// using an optional <paramref name="comparer"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <param name="comparer">An optional equality comparer.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = comparer;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is greater than <paramref name="valueToCompare"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property value is greater than <paramref name="valueToCompare"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is greater than the value of the property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is greater than the nullable property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is greater than the nullable property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is greater than the property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is greater than or equal to <paramref name="valueToCompare"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property value is greater than or equal to <paramref name="valueToCompare"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is greater than or equal to the value of the property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is greater than or equal to the nullable property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is greater than or equal to the nullable property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is greater than or equal to the property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is less than <paramref name="valueToCompare"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property value is less than <paramref name="valueToCompare"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is less than the value of the property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is less than the nullable property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is less than the nullable property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is less than the property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is less than or equal to <paramref name="valueToCompare"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property value is less than or equal to <paramref name="valueToCompare"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="valueToCompare">The value to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures the property value is less than or equal to the value of the property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is less than or equal to the nullable property selected by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is less than or equal to the nullable property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the nullable property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }

    /// <summary>
    /// Ensures a nullable value-type property is less than or equal to the property selected by <paramref name="expression"/> when not null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">An expression selecting the property to compare against.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, TProperty?>();
    }
}
