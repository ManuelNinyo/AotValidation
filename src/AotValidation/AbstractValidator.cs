using System.Linq.Expressions;
using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Base class for object validators. Calls to <see cref="Validate(T)"/> and <see cref="ValidateAndThrow(T)"/>
/// on concrete subclasses are intercepted at compile time by <c>AotValidation.Generator</c> with zero reflection.
/// </summary>
/// <typeparam name="T">The type of the object being validated.</typeparam>
public abstract class AbstractValidator<T> : IValidator<T>
{
    private CascadeMode? _classLevelCascadeMode;
    private CascadeMode? _ruleLevelCascadeMode;

    /// <summary>
    /// Sets the cascade mode for all rules within this validator.
    /// </summary>
    public CascadeMode ClassLevelCascadeMode
    {
        get => _classLevelCascadeMode ?? ValidatorOptions.Global.DefaultClassLevelCascadeMode;
        set => _classLevelCascadeMode = value;
    }

    /// <summary>
    /// Sets the default cascade mode for validators within each rule.
    /// </summary>
    public CascadeMode RuleLevelCascadeMode
    {
        get => _ruleLevelCascadeMode ?? ValidatorOptions.Global.DefaultRuleLevelCascadeMode;
        set => _ruleLevelCascadeMode = value;
    }

    /// <summary>
    /// Defines a validation rule for a specific property.
    /// </summary>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="expression">A member-access lambda selecting the property.</param>
    /// <returns>An <see cref="IRuleBuilderInitial{T, TProperty}"/> for chaining rule validators.</returns>
#pragma warning disable CA1822 // Instance method required for FluentValidation.AbstractValidator<T> API parity.
    public IRuleBuilderInitial<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Initial<T, TProperty>();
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

        if (Internal.ValidatorDispatcher.TryValidate<T, ValidationResult>(GetType(), instance, out var result))
        {
            return result;
        }

        throw new InvalidOperationException(
            $"Call to '{GetType().Name}.Validate({typeof(T).Name})' was not intercepted by AotValidation.Generator. " +
            "Ensure AotValidation.Generator is referenced and check for AOTV001 diagnostics.");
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
