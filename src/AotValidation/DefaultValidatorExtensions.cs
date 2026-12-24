#pragma warning disable MA0048 // RuleBuilderState is an internal helper scoped to DefaultValidatorExtensions.
namespace AotValidation;

/// <summary>
/// Default fluent validation rule extensions compatible with FluentValidation.
/// </summary>
public static partial class DefaultValidatorExtensions
{
    /// <summary>
    /// Ensures the property value is not null.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> NotNull<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures the property value is not null or empty (or whitespace for strings).
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> NotEmpty<T, TProperty>(this IRuleBuilder<T, TProperty> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return RuleBuilderState.Instance<T, TProperty>();
    }

    /// <summary>
    /// Ensures a string property has at least <paramref name="minimumLength"/> characters.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MinimumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, int minimumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(minimumLength);
        return RuleBuilderState.Instance<T, string?>();
    }

    /// <summary>
    /// Ensures a string property has at most <paramref name="maximumLength"/> characters.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> MaximumLength<T>(this IRuleBuilder<T, string?> ruleBuilder, int maximumLength)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);
        return RuleBuilderState.Instance<T, string?>();
    }
}

internal static class RuleBuilderState
{
    public static IRuleBuilderOptions<T, TProperty> Instance<T, TProperty>() => RuleBuilder<T, TProperty>.Shared;

    public static IRuleBuilderInitial<T, TProperty> Initial<T, TProperty>() => RuleBuilder<T, TProperty>.Shared;

    private sealed class RuleBuilder<T, TProperty> : IRuleBuilderInitial<T, TProperty>, IRuleBuilderOptions<T, TProperty>
    {
        public static readonly RuleBuilder<T, TProperty> Shared = new();
    }
}
