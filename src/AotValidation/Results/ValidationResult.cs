namespace AotValidation.Results;

/// <summary>
/// The result of running a validator.
/// </summary>
public class ValidationResult
{
    private static readonly List<ValidationFailure> EmptyErrors = new(0);

    /// <summary>
    /// Shared valid result instance used to avoid heap allocations on the happy path.
    /// </summary>
    public static ValidationResult Valid { get; } = new(EmptyErrors, copyList: false);

    private List<ValidationFailure> _errors;

    /// <summary>
    /// Creates a new valid <see cref="ValidationResult"/>.
    /// </summary>
    public ValidationResult()
    {
        _errors = EmptyErrors;
    }

    /// <summary>
    /// Creates a new <see cref="ValidationResult"/> from a collection of failures.
    /// </summary>
    /// <param name="failures">The validation failures.</param>
    public ValidationResult(IEnumerable<ValidationFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(failures);
        _errors = failures as List<ValidationFailure> ?? [.. failures];
    }

    internal ValidationResult(List<ValidationFailure> failures, bool copyList)
    {
        _errors = copyList ? [.. failures] : failures;
    }

    /// <summary>
    /// Gets a value indicating whether validation succeeded with no errors.
    /// </summary>
    public virtual bool IsValid => _errors.Count == 0;

    /// <summary>
    /// Gets or sets the collection of validation errors.
    /// </summary>
    public List<ValidationFailure> Errors
    {
        get => _errors;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _errors = value;
        }
    }

    /// <summary>
    /// Joins all error messages separated by the default newline sequence.
    /// </summary>
    public override string ToString() => ToString(Environment.NewLine);

    /// <summary>
    /// Joins all error messages separated by <paramref name="separator"/>.
    /// </summary>
    /// <param name="separator">The separator string.</param>
    public string ToString(string separator)
    {
        if (_errors.Count == 0)
        {
            return string.Empty;
        }

        if (_errors.Count == 1)
        {
            return _errors[0].ErrorMessage;
        }

        return string.Join(separator, _errors.ConvertAll(static f => f.ErrorMessage));
    }
}
