using System.Linq.Expressions;
using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Base class for object validators. Calls to <see cref="Validate(T)"/> on concrete subclasses
/// are intercepted at compile time by <c>AotValidation.Generator</c> with zero reflection.
/// </summary>
/// <typeparam name="T">The type of the object being validated.</typeparam>
public abstract class AbstractValidator<T> : IValidator<T>
{
    /// <summary>
    /// Defines a validation rule for a specific property.
    /// </summary>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="expression">A member-access lambda selecting the property.</param>
    protected static IRuleBuilderInitial<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return RuleBuilderState.Initial<T, TProperty>();
    }

    /// <summary>
    /// Validates the specified instance.
    /// </summary>
    /// <param name="instance">The object to validate.</param>
    /// <returns>A <see cref="ValidationResult"/> representing the outcome.</returns>
    public virtual ValidationResult Validate(T instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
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
}
