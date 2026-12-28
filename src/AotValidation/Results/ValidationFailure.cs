using System.Text.Json.Serialization;

namespace AotValidation.Results;

/// <summary>
/// Defines a validation failure.
/// </summary>
[JsonConverter(typeof(ValidationFailureJsonConverter))]
public class ValidationFailure
{
    /// <summary>
    /// Initializes a new instance of <see cref="ValidationFailure"/>.
    /// </summary>
    public ValidationFailure()
    {
        PropertyName = string.Empty;
        ErrorMessage = string.Empty;
    }

    /// <summary>
    /// Initializes a new instance of <see cref="ValidationFailure"/>.
    /// </summary>
    /// <param name="propertyName">The name of the property that failed validation.</param>
    /// <param name="errorMessage">The error message.</param>
    public ValidationFailure(string propertyName, string errorMessage)
        : this(propertyName, errorMessage, attemptedValue: null)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="ValidationFailure"/>.
    /// </summary>
    /// <param name="propertyName">The name of the property that failed validation.</param>
    /// <param name="errorMessage">The error message.</param>
    /// <param name="attemptedValue">The property value that caused the failure.</param>
    public ValidationFailure(string propertyName, string errorMessage, object? attemptedValue)
    {
        PropertyName = propertyName;
        ErrorMessage = errorMessage;
        AttemptedValue = attemptedValue;
    }

    /// <summary>
    /// Gets or sets the name of the property.
    /// </summary>
    public string PropertyName { get; set; }

    /// <summary>
    /// Gets or sets the error message.
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the property value that caused the failure.
    /// </summary>
    public object? AttemptedValue { get; set; }

    /// <summary>
    /// Gets or sets custom state associated with the failure.
    /// </summary>
    public object? CustomState { get; set; }

    /// <summary>
    /// Gets or sets the custom severity level associated with the failure.
    /// </summary>
    public Severity Severity { get; set; } = Severity.Error;

    /// <summary>
    /// Gets or sets the error code.
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Gets or sets the formatted message placeholder values.
    /// </summary>
    public Dictionary<string, object?>? FormattedMessagePlaceholderValues { get; set; }

    /// <summary>
    /// Creates a textual representation of the failure.
    /// </summary>
    public override string ToString() => ErrorMessage ?? string.Empty;
}
