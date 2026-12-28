namespace AotValidation;

/// <summary>
/// Fluent validation rule extensions for <c>Custom</c> rules compatible with FluentValidation.
/// </summary>
public static class CustomRuleExtensions
{
    /// <summary>
    /// Defines a custom validator on the current rule builder that can add one or more failures
    /// through the provided <see cref="ValidationContext{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="action">An action receiving the property value and <see cref="ValidationContext{T}"/>.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Custom<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        Action<TProperty, ValidationContext<T>> action)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(action);
        return RuleBuilderState.Instance<T, TProperty>();
    }
}
