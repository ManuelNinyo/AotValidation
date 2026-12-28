using System.Linq.Expressions;
using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Fluent configuration options for validation rules compatible with FluentValidation.
/// </summary>
public static class DefaultValidatorOptions
{
    /// <summary>
    /// Specifies the cascade mode for validators within this rule.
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
    /// Specifies a custom error message to use if validation fails.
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
    /// Specifies a custom error message provider to use if validation fails.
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
    /// Specifies a custom error message provider accepting the instance and property value to use if validation fails.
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
    /// Specifies a custom error code to use if validation fails.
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
    /// Specifies a custom display name for the property in error messages.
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
    /// Specifies a custom display name provider for the property in error messages.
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
    /// Overrides the property name recorded on <see cref="ValidationFailure.PropertyName"/>.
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
    /// Overrides the property name recorded on <see cref="ValidationFailure.PropertyName"/> using a member expression.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> OverridePropertyName<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Expression<Func<T, object?>> expr)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(expr);
        return rule;
    }

    /// <summary>
    /// Specifies a custom severity for validation failures produced by the current validator.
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
    /// Specifies a custom severity provider for validation failures produced by the current validator.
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
    /// Specifies a custom severity provider accepting the instance and property value.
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
    /// Specifies custom state to attach to the <see cref="ValidationFailure"/> when validation fails.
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
    /// Specifies custom state accepting the instance and property value to attach when validation fails.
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
    /// Defines dependent rules that will run only if the parent rule succeeds with no failures.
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
    /// Registers a callback invoked lazily when the current validator fails.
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
    /// Registers a callback accepting the instance and property value invoked lazily when the current validator fails.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> OnFailure<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Action<T, TProperty> onFailure)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(onFailure);
        return rule;
    }

    /// <summary>
    /// Registers a callback accepting the instance, property value, and failure invoked lazily when the current validator fails.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> OnFailure<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Action<T, TProperty, ValidationFailure> onFailure)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(onFailure);
        return rule;
    }
}
