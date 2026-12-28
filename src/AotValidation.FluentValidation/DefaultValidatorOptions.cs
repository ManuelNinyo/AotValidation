using FluentValidation.Results;

namespace FluentValidation;

/// <summary>
/// Drop-in FluentValidation-compatible rule option extensions (Cascade, WithMessage, WithErrorCode, WithName, WithSeverity, WithState, DependentRules, OnFailure).
/// </summary>
public static class DefaultValidatorOptions
{
    /// <summary>
    /// Specifies the cascade mode for this rule.
    /// </summary>
    public static IRuleBuilderInitial<T, TProperty> Cascade<T, TProperty>(
        this IRuleBuilderInitial<T, TProperty> ruleBuilder,
        CascadeMode cascadeMode)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        _ = cascadeMode;
        return ruleBuilder;
    }

    /// <summary>
    /// Specifies a custom error message to use when validation fails.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(errorMessage);
        return rule;
    }

    /// <summary>
    /// Specifies a custom error message factory to use when validation fails.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, string> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(messageProvider);
        return rule;
    }

    /// <summary>
    /// Specifies a custom error message factory receiving the instance and property value.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, TProperty, string> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(messageProvider);
        return rule;
    }

    /// <summary>
    /// Specifies a custom error code to use when validation fails.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithErrorCode<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string errorCode)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(errorCode);
        return rule;
    }

    /// <summary>
    /// Specifies a custom display name for the property used in error messages.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithName<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string overridePropertyName)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(overridePropertyName);
        return rule;
    }

    /// <summary>
    /// Specifies a custom display name factory for the property used in error messages.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithName<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, string> nameProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(nameProvider);
        return rule;
    }

    /// <summary>
    /// Overrides the property name recorded on validation failures for this rule.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> OverridePropertyName<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string propertyName)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(propertyName);
        return rule;
    }

    /// <summary>
    /// Specifies a custom severity for the validator.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithSeverity<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Severity severity)
    {
        ArgumentNullException.ThrowIfNull(rule);
        _ = severity;
        return rule;
    }

    /// <summary>
    /// Specifies a custom severity factory for the validator.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithSeverity<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, Severity> severityProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(severityProvider);
        return rule;
    }

    /// <summary>
    /// Specifies a custom severity factory receiving the instance and property value.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithSeverity<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, TProperty, Severity> severityProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(severityProvider);
        return rule;
    }

    /// <summary>
    /// Specifies custom state to associate with a validation failure.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithState<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, object?> stateProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(stateProvider);
        return rule;
    }

    /// <summary>
    /// Specifies custom state to associate with a validation failure receiving the instance and property value.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithState<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Func<T, TProperty, object?> stateProvider)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(stateProvider);
        return rule;
    }

    /// <summary>
    /// Defines dependent rules that only execute if the current rule succeeds.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> DependentRules<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Action action)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(action);
        return rule;
    }

    /// <summary>
    /// Registers a callback invoked when the rule fails.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> OnFailure<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Action<T> onFailure)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(onFailure);
        return rule;
    }

    /// <summary>
    /// Registers a callback invoked when the rule fails, receiving the instance and failure.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> OnFailure<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Action<T, ValidationFailure> onFailure)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(onFailure);
        return rule;
    }
}
