namespace AotValidation.Results;

/// <summary>
/// Defines a validation failure.
/// </summary>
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

    /// <summary>The name of the property.</summary>
    public string PropertyName { get; set; }

    /// <summary>The error message.</summary>
    public string ErrorMessage { get; set; }

    /// <summary>The property value that caused the failure.</summary>
    public object? AttemptedValue { get; set; }

    /// <summary>Severity associated with the failure.</summary>
    public Severity Severity { get; set; } = Severity.Error;

    /// <summary>Gets or sets the error code.</summary>
    public string? ErrorCode { get; set; }

    /// <summary>Returns a textual representation of the failure.</summary>
    public override string ToString() => ErrorMessage;
}
