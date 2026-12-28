#pragma warning disable MA0048 // Bridge file mirrors FluentValidation validator contracts.
using System.Linq.Expressions;
using FluentValidation.Results;

namespace FluentValidation;

/// <summary>
/// Drop-in FluentValidation-compatible non-generic validator interface.
/// </summary>
public interface IValidator
{
    /// <summary>
    /// Checks to see whether the validator can validate objects of the specified type.
    /// </summary>
    /// <param name="type">The type to check.</param>
    /// <returns><see langword="true"/> if this validator can validate instances of <paramref name="type"/>; otherwise <see langword="false"/>.</returns>
    bool CanValidateInstancesOfType(Type type);
}

/// <summary>
/// Drop-in FluentValidation-compatible generic validator interface.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
public interface IValidator<in T> : IValidator
{
    /// <summary>
    /// Validates the specified instance.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    /// <returns>A <see cref="ValidationResult"/> representing the outcome.</returns>
    ValidationResult Validate(T instance);

    /// <summary>
    /// Validates the specified instance and throws <see cref="ValidationException"/> if invalid.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    void ValidateAndThrow(T instance);
}

/// <summary>
/// Drop-in FluentValidation-compatible validator base class intercepted by <c>AotValidation.Generator</c>.
/// </summary>
/// <typeparam name="T">The type of the object being validated.</typeparam>
public abstract class AbstractValidator<T> : IValidator<T>
{
    /// <summary>
    /// Gets or sets the cascade mode applied across different rules in this validator.
    /// </summary>
    public CascadeMode ClassLevelCascadeMode { get; set; } = ValidatorOptions.Global.DefaultClassLevelCascadeMode;

    /// <summary>
    /// Gets or sets the cascade mode applied across validators chained within a single rule.
    /// </summary>
    public CascadeMode RuleLevelCascadeMode { get; set; } = ValidatorOptions.Global.DefaultRuleLevelCascadeMode;

    /// <summary>
    /// Defines a validation rule for a property.
    /// </summary>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="expression">A member-access lambda selecting the property.</param>
    /// <returns>An <see cref="IRuleBuilderInitial{T, TProperty}"/> for chaining rule validators.</returns>
#pragma warning disable CA1822 // Instance method required for FluentValidation.AbstractValidator<T> API parity.
    public IRuleBuilderInitial<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilderState.Initial<T, TProperty>();
    }
#pragma warning restore CA1822

    /// <summary>
    /// Validates the specified instance.
    /// </summary>
    /// <param name="instance">The object to validate.</param>
    /// <returns>A <see cref="ValidationResult"/> representing the outcome.</returns>
    public virtual ValidationResult Validate(T instance)
    {
        if (instance is null)
        {
            throw new ArgumentNullException(nameof(instance));
        }

        if (AotValidation.Internal.ValidatorDispatcher.TryValidate<T, ValidationResult>(GetType(), instance, out var result))
        {
            return result;
        }

        throw new InvalidOperationException(
            $"Call to '{GetType().Name}.Validate({typeof(T).Name})' was not intercepted by AotValidation.Generator.");
    }

    /// <summary>
    /// Validates the specified instance and throws <see cref="ValidationException"/> when invalid.
    /// </summary>
    /// <param name="instance">The object to validate.</param>
    public virtual void ValidateAndThrow(T instance)
    {
        var result = Validate(instance);
        if (!result.IsValid)
        {
            throw new ValidationException(result.Errors);
        }
    }

    /// <inheritdoc />
    public virtual bool CanValidateInstancesOfType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return typeof(T).IsAssignableFrom(type);
    }
}
