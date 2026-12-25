#pragma warning disable MA0048 // Partial class split across rule category files.
namespace AotValidation;

public static partial class DefaultValidatorExtensions
{
    /// <summary>
    /// Ensures the property value is null.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Null<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is null, empty, whitespace (for strings), an empty collection, or the default value for value types.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <returns>The rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> Empty<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return RuleBuilderState.Instance<T, TProperty>();
    }
}
