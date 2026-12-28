using System.Text.RegularExpressions;

namespace AotValidation;

/// <summary>
/// Fluent validation rule extensions for string format and regular expression rules compatible with FluentValidation.
/// </summary>
public static class StringFormatRuleExtensions
{
    /// <summary>
    /// Ensures the string property is a valid email address.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="mode">The email validation mode to use.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> EmailAddress<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        EmailValidationMode mode = EmailValidationMode.AspNetCoreCompatible)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = mode;
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property is a valid credit card number using the Luhn checksum algorithm.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> CreditCard<T>(
        this IRuleBuilder<T, string?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property matches the specified regular expression pattern.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">The regular expression pattern to match.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property matches the specified regular expression pattern using the given options.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">The regular expression pattern to match.</param>
    /// <param name="options">The regular expression options.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string expression,
        RegexOptions options)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = options;
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property matches the specified <see cref="Regex"/> instance.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="regex">The compiled or configured <see cref="Regex"/> instance.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Regex regex)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(regex);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property matches the regular expression pattern returned by <paramref name="expression"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">A function returning the regular expression pattern for the instance.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Func<T, string?> expression)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property matches the regular expression pattern returned by <paramref name="expression"/> using the given options.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="expression">A function returning the regular expression pattern for the instance.</param>
    /// <param name="options">The regular expression options.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Func<T, string?> expression,
        RegexOptions options)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(expression);
        _ = options;
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures the string property matches the <see cref="Regex"/> instance returned by <paramref name="regexFunc"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder on which the validator should be defined.</param>
    /// <param name="regexFunc">A function returning the <see cref="Regex"/> instance for the instance.</param>
    /// <returns>The rule builder options for fluent chaining.</returns>
    public static IRuleBuilderOptions<T, string?> Matches<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Func<T, Regex?> regexFunc)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(regexFunc);
        return RuleBuilderState.Instance<T, string?>();
    }
}
