using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// An exception that represents failed validation.
/// </summary>
public class ValidationException : Exception
{
    /// <summary>
    /// Creates a new <see cref="ValidationException"/>.
    /// </summary>
    public ValidationException()
        : base("Validation failed.")
    {
        Errors = [];
    }

    /// <summary>
    /// Creates a new <see cref="ValidationException"/> with a message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public ValidationException(string message)
        : base(message)
    {
        Errors = [];
    }

    /// <summary>
    /// Creates a new <see cref="ValidationException"/> with a message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
        Errors = [];
    }

    /// <summary>
    /// Creates a new <see cref="ValidationException"/> with the specified validation failures.
    /// </summary>
    /// <param name="errors">The validation failures.</param>
    public ValidationException(IEnumerable<ValidationFailure> errors)
        : base(BuildErrorMessage(errors))
    {
        Errors = errors as IReadOnlyList<ValidationFailure> ?? [.. errors];
    }

    /// <summary>
    /// Gets the validation errors that caused this exception.
    /// </summary>
    public IEnumerable<ValidationFailure> Errors { get; }

    private static string BuildErrorMessage(IEnumerable<ValidationFailure> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var list = errors as IReadOnlyList<ValidationFailure> ?? [.. errors];
        if (list.Count == 0)
        {
            return "Validation failed.";
        }

        return $"Validation failed: {list[0].PropertyName}: {list[0].ErrorMessage}";
    }
}
