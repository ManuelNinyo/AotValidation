using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Defines a validator for a particular type.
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
/// Defines a validator for a particular type.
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
