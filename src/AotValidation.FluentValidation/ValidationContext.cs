#pragma warning disable MA0048 // IValidationContext and ValidationContext<T> are paired FluentValidation types.
using FluentValidation.Results;

namespace FluentValidation;

/// <summary>
/// Non-generic validation context interface.
/// </summary>
public interface IValidationContext
{
    /// <summary>
    /// Gets the object currently being validated.
    /// </summary>
    object InstanceToValidate { get; }

    /// <summary>
    /// Gets additional data associated with the validation request.
    /// </summary>
    IDictionary<string, object> RootContextData { get; }
}

/// <summary>
/// Validation context for a specific model type, used in custom validation rules.
/// </summary>
/// <typeparam name="T">The type of the object being validated.</typeparam>
public sealed class ValidationContext<T> : IValidationContext
{
    private readonly List<ValidationFailure> _failures;
    private Dictionary<string, object>? _rootContextData;

    /// <summary>
    /// Initializes a new instance of <see cref="ValidationContext{T}"/>.
    /// </summary>
    /// <param name="instanceToValidate">The instance being validated.</param>
    public ValidationContext(T instanceToValidate)
        : this(instanceToValidate, propertyPath: string.Empty, displayName: string.Empty, failures: null)
    {
    }

    internal ValidationContext(
        T instanceToValidate,
        string propertyPath,
        string displayName,
        List<ValidationFailure>? failures)
    {
        InstanceToValidate = instanceToValidate;
        PropertyPath = propertyPath;
        DisplayName = displayName;
        _failures = failures ?? [];
    }

    /// <summary>
    /// Gets the object currently being validated.
    /// </summary>
    public T InstanceToValidate { get; }

    /// <inheritdoc />
    object IValidationContext.InstanceToValidate => InstanceToValidate!;

    /// <inheritdoc />
    public IDictionary<string, object> RootContextData => _rootContextData ??= new Dictionary<string, object>(StringComparer.Ordinal);

    /// <summary>
    /// Gets the property path of the current rule.
    /// </summary>
    public string PropertyPath { get; }

    /// <summary>
    /// Gets the display name of the current property.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// Gets the failures recorded against this context.
    /// </summary>
    internal List<ValidationFailure> Failures => _failures;

    /// <summary>
    /// Adds a validation failure for the current property.
    /// </summary>
    /// <param name="errorMessage">The error message.</param>
    public void AddFailure(string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);
        _failures.Add(new ValidationFailure(PropertyPath, errorMessage));
    }

    /// <summary>
    /// Adds a validation failure for a specific property.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    /// <param name="errorMessage">The error message.</param>
    public void AddFailure(string propertyName, string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);
        _failures.Add(new ValidationFailure(propertyName ?? string.Empty, errorMessage));
    }

    /// <summary>
    /// Adds a pre-constructed <see cref="ValidationFailure"/>.
    /// </summary>
    /// <param name="failure">The failure to add.</param>
    public void AddFailure(ValidationFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        _failures.Add(failure);
    }
}
