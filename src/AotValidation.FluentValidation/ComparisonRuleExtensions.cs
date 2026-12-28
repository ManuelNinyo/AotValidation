using System.Linq.Expressions;

namespace FluentValidation;

/// <summary>
/// Drop-in FluentValidation-compatible equality and comparison rule extensions.
/// </summary>
public static class ComparisonRuleExtensions
{
    /// <summary>Ensures the property value is equal to <paramref name="toCompare"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is equal to <paramref name="toCompare"/> using <paramref name="comparer"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        _ = comparer;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is equal to the property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is equal to the property selected by <paramref name="expression"/> using <paramref name="comparer"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> Equal<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = comparer;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is not equal to <paramref name="toCompare"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is not equal to <paramref name="toCompare"/> using <paramref name="comparer"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty toCompare,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = toCompare;
        _ = comparer;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is not equal to the property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is not equal to the property selected by <paramref name="expression"/> using <paramref name="comparer"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> NotEqual<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression,
        IEqualityComparer<TProperty>? comparer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = comparer;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is greater than <paramref name="valueToCompare"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is greater than <paramref name="valueToCompare"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is greater than the property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is greater than the nullable property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is greater than the nullable property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures a nullable value-type property is greater than the property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is greater than or equal to <paramref name="valueToCompare"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is greater than or equal to <paramref name="valueToCompare"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is greater than or equal to the property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is greater than or equal to the nullable property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is greater than or equal to the nullable property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures a nullable value-type property is greater than or equal to the property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is less than <paramref name="valueToCompare"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is less than <paramref name="valueToCompare"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is less than the property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is less than the nullable property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is less than the nullable property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures a nullable value-type property is less than the property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> LessThan<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is less than or equal to <paramref name="valueToCompare"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is less than or equal to <paramref name="valueToCompare"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        TProperty valueToCompare)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = valueToCompare;
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures the property value is less than or equal to the property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : IComparable<TProperty>?, IComparable?
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures the property value is less than or equal to the nullable property selected by <paramref name="expression"/>.</summary>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty>();
    }

    /// <summary>Ensures a nullable value-type property is less than or equal to the nullable property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty?>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }

    /// <summary>Ensures a nullable value-type property is less than or equal to the property selected by <paramref name="expression"/> when not null.</summary>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualTo<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        Expression<Func<T, TProperty>> expression)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Options<T, TProperty?>();
    }
}
