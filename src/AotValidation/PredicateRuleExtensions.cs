namespace AotValidation;

/// <summary>
/// Fluent validation rule extensions for custom predicate (<c>Must</c>) rules compatible with FluentValidation.
/// </summary>
public static class PredicateRuleExtensions
{
    /// <summary>
    /// Defines a predicate validator on the current rule builder using a lambda expression.
    /// Validation will fail if the specified lambda returns <see langword="false"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="predicate">A predicate that accepts the property value and returns <see langword="true"/> when valid.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Must<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Func<TProperty, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(predicate);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Defines a predicate validator on the current rule builder using a lambda expression
    /// that receives both the root instance and the property value.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="predicate">A predicate that accepts the root instance and property value and returns <see langword="true"/> when valid.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Must<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Func<T, TProperty, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(predicate);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Defines a predicate validator on the current rule builder using a lambda expression
    /// that receives the root instance, property value, and <see cref="ValidationContext{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="predicate">A predicate that accepts the root instance, property value, and validation context and returns <see langword="true"/> when valid.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Must<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Func<T, TProperty, ValidationContext<T>, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(predicate);
        return RuleBuilderState.Instance<T, TProperty>();
    }
}
