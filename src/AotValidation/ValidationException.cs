using System.Text;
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
        : this(message, [])
    {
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
    /// Creates a new <see cref="ValidationException"/> with a message and validation failures.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="errors">The validation failures.</param>
    public ValidationException(string message, IEnumerable<ValidationFailure> errors)
        : base(message)
    {
        Errors = MaterializeErrors(errors);
    }

    /// <summary>
    /// Creates a new <see cref="ValidationException"/> with a message, validation failures, and an option to append the default error summary.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="errors">The validation failures.</param>
    /// <param name="appendDefaultMessage">Appends the default validation error message to <paramref name="message"/> when <see langword="true"/>.</param>
    public ValidationException(string message, IEnumerable<ValidationFailure> errors, bool appendDefaultMessage)
        : base(appendDefaultMessage ? $"{message} {BuildErrorMessage(errors)}" : message)
    {
        Errors = MaterializeErrors(errors);
    }

    /// <summary>
    /// Creates a new <see cref="ValidationException"/> with the specified validation failures.
    /// </summary>
    /// <param name="errors">The validation failures.</param>
    public ValidationException(IEnumerable<ValidationFailure> errors)
        : base(BuildErrorMessage(errors))
    {
        Errors = MaterializeErrors(errors);
    }

    /// <summary>
    /// Gets the validation errors that caused this exception.
    /// </summary>
    public IEnumerable<ValidationFailure> Errors { get; }

    private static IReadOnlyList<ValidationFailure> MaterializeErrors(IEnumerable<ValidationFailure>? errors)
    {
        if (errors is null)
        {
            return [];
        }

        return errors as IReadOnlyList<ValidationFailure> ?? [.. errors];
    }

    private static string BuildErrorMessage(IEnumerable<ValidationFailure> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var sb = new StringBuilder("Validation failed: ");
        foreach (var error in errors)
        {
            if (error is null)
            {
                continue;
            }

            sb.Append(Environment.NewLine)
              .Append(" -- ")
              .Append(error.PropertyName)
              .Append(": ")
              .Append(error.ErrorMessage)
              .Append(" Severity: ")
              .Append(FormatSeverity(error.Severity));
        }

        return sb.ToString();
    }

    private static string FormatSeverity(Severity severity) => severity switch
    {
        Severity.Error => nameof(Severity.Error),
        Severity.Warning => nameof(Severity.Warning),
        Severity.Info => nameof(Severity.Info),
        _ => severity.ToString(),
    };
}
