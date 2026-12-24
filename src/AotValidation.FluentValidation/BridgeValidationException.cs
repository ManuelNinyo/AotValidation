#pragma warning disable MA0048 // Bridge file mirrors FluentValidation.ValidationException.
using FluentValidation.Results;

namespace FluentValidation;

/// <summary>
/// Drop-in compatible validation exception forwarding to <see cref="AotValidation.ValidationException"/>.
/// </summary>
public class ValidationException : AotValidation.ValidationException
{
    /// <summary>
    /// Creates a new <see cref="ValidationException"/>.
    /// </summary>
    public ValidationException()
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
    /// Creates a new <see cref="ValidationException"/> with a message and validation failures.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="errors">The validation failures.</param>
    public ValidationException(string message, IEnumerable<ValidationFailure> errors)
        : base(message, errors)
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
        : base(message, errors, appendDefaultMessage)
    {
        Errors = MaterializeErrors(errors);
    }

    /// <summary>
    /// Creates a new <see cref="ValidationException"/> with the specified validation failures.
    /// </summary>
    /// <param name="errors">The validation failures.</param>
    public ValidationException(IEnumerable<ValidationFailure> errors)
        : base(errors)
    {
        Errors = MaterializeErrors(errors);
    }

    /// <summary>
    /// Gets the validation errors that caused this exception.
    /// </summary>
    public new IEnumerable<ValidationFailure> Errors { get; }

    private static IReadOnlyList<ValidationFailure> MaterializeErrors(IEnumerable<ValidationFailure>? errors)
    {
        if (errors is null)
        {
            return [];
        }

        return errors as IReadOnlyList<ValidationFailure> ?? [.. errors];
    }
}
