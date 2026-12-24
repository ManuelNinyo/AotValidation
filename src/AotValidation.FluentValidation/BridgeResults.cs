#pragma warning disable CA1002, MA0016, MA0048 // Bridge types mirror FluentValidation.Results API.
namespace FluentValidation.Results;

/// <summary>
/// Drop-in compatible validation failure type forwarding to <c>AotValidation</c>.
/// </summary>
public class ValidationFailure : AotValidation.Results.ValidationFailure
{
    /// <summary>Initializes a new instance of <see cref="ValidationFailure"/>.</summary>
    public ValidationFailure()
    {
    }

    /// <summary>Initializes a new instance of <see cref="ValidationFailure"/>.</summary>
    public ValidationFailure(string propertyName, string errorMessage)
        : base(propertyName, errorMessage)
    {
    }

    /// <summary>Initializes a new instance of <see cref="ValidationFailure"/>.</summary>
    public ValidationFailure(string propertyName, string errorMessage, object? attemptedValue)
        : base(propertyName, errorMessage, attemptedValue)
    {
    }
}

/// <summary>
/// Drop-in compatible validation result type forwarding to <c>AotValidation</c>.
/// </summary>
public class ValidationResult
{
    private static readonly List<ValidationFailure> EmptyErrors = new(0);

    /// <summary>Shared valid result instance allocating zero bytes on the happy path.</summary>
    public static ValidationResult Valid { get; } = new(EmptyErrors);

    /// <summary>Creates a valid <see cref="ValidationResult"/>.</summary>
    public ValidationResult()
    {
        Errors = EmptyErrors;
    }

    /// <summary>Creates a <see cref="ValidationResult"/> from failures.</summary>
    public ValidationResult(List<ValidationFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(failures);
        Errors = failures;
    }

    /// <summary>Indicates whether validation passed with no errors.</summary>
    public bool IsValid => Errors.Count == 0;

    /// <summary>Gets the collection of validation errors.</summary>
    public List<ValidationFailure> Errors { get; }
}
