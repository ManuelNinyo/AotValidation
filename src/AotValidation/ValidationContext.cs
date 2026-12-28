#pragma warning disable MA0048 // IValidationContext is colocated with ValidationContext<T>.
using AotValidation.Internal;
using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Non-generic validation context contract compatible with FluentValidation.
/// </summary>
public interface IValidationContext
{
    /// <summary>
    /// Gets the object currently being validated.
    /// </summary>
    object InstanceToValidate { get; }
}

/// <summary>
/// Validation context passed to custom rules and context-aware predicates.
/// </summary>
/// <typeparam name="T">The type of the object being validated.</typeparam>
public class ValidationContext<T> : IValidationContext
{
    private List<ValidationFailure>? _errors;
    private MessageFormatter? _messageFormatter;

    /// <summary>
    /// Initializes a new instance of <see cref="ValidationContext{T}"/> for the specified object.
    /// </summary>
    /// <param name="instanceToValidate">The object to validate.</param>
    public ValidationContext(T instanceToValidate)
    {
        InstanceToValidate = instanceToValidate;
        PropertyPath = string.Empty;
        DisplayName = string.Empty;
    }

    /// <summary>
    /// Gets the object currently being validated.
    /// </summary>
    public T InstanceToValidate { get; private set; }

    /// <inheritdoc />
    object IValidationContext.InstanceToValidate => InstanceToValidate!;

    /// <summary>
    /// Gets the full property path for the rule currently being evaluated, or <see cref="string.Empty"/> for model-level rules.
    /// </summary>
    public string PropertyPath { get; internal set; }

    /// <summary>
    /// Gets the display name for the property currently being evaluated.
    /// </summary>
    public string DisplayName { get; internal set; }

    /// <summary>
    /// Gets the message formatter used to substitute placeholders in failure messages.
    /// </summary>
    public MessageFormatter MessageFormatter => _messageFormatter ??= new MessageFormatter();

    /// <summary>
    /// Adds a <see cref="ValidationFailure"/> to the validation result.
    /// </summary>
    /// <param name="failure">The failure to add.</param>
    public void AddFailure(ValidationFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        _errors ??= new List<ValidationFailure>(4);
        _errors.Add(failure);
    }

    /// <summary>
    /// Adds a validation failure for the specified property name and error message.
    /// </summary>
    /// <param name="propertyName">The property name associated with the failure.</param>
    /// <param name="errorMessage">The error message (supports <see cref="MessageFormatter"/> placeholders).</param>
    public void AddFailure(string propertyName, string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);
        var formatted = FormatMessage(errorMessage);
        _errors ??= new List<ValidationFailure>(4);
        _errors.Add(new ValidationFailure(propertyName ?? string.Empty, formatted));
    }

    /// <summary>
    /// Adds a validation failure for the current rule's property path with the specified error message.
    /// </summary>
    /// <param name="errorMessage">The error message (supports <see cref="MessageFormatter"/> placeholders).</param>
    public void AddFailure(string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);
        var formatted = FormatMessage(errorMessage);
        _errors ??= new List<ValidationFailure>(4);
        _errors.Add(new ValidationFailure(PropertyPath, formatted));
    }

    internal void Initialize(T instance, string propertyPath, string displayName)
    {
        InstanceToValidate = instance;
        PropertyPath = propertyPath;
        DisplayName = displayName;
        _errors = null;
        _messageFormatter?.Reset();
    }

    internal List<ValidationFailure>? DetachErrorsAndReset()
    {
        var errors = _errors;
        _errors = null;
        InstanceToValidate = default!;
        PropertyPath = string.Empty;
        DisplayName = string.Empty;
        _messageFormatter?.Reset();
        return errors;
    }

    private string FormatMessage(string errorMessage)
    {
        if (_messageFormatter is null)
        {
            return errorMessage;
        }

        if (!_messageFormatter.PlaceholderValues.ContainsKey(MessageFormatter.PropertyName))
        {
            _messageFormatter.AppendPropertyName(DisplayName);
        }

        return _messageFormatter.BuildMessage(errorMessage);
    }
}
