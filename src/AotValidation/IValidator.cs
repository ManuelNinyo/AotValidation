using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Defines a validator for a particular type.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
public interface IValidator<in T>
{
    /// <summary>
    /// Validates the specified instance.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    ValidationResult Validate(T instance);

    /// <summary>
    /// Validates the specified instance and throws <see cref="ValidationException"/> if invalid.
    /// </summary>
    /// <param name="instance">The instance to validate.</param>
    void ValidateAndThrow(T instance);
}
