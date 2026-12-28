#pragma warning disable CA1002, CA2227, MA0016, MA0048 // Bridge types mirror FluentValidation.Results API.
using System.Text.Json.Serialization;

namespace FluentValidation.Results;

/// <summary>
/// Drop-in compatible validation failure type forwarding to <c>AotValidation</c>.
/// </summary>
[JsonConverter(typeof(ValidationFailureJsonConverter))]
public class ValidationFailure : AotValidation.Results.ValidationFailure
{
    /// <summary>
    /// Initializes a new instance of <see cref="ValidationFailure"/>.
    /// </summary>
    public ValidationFailure()
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="ValidationFailure"/>.
    /// </summary>
    /// <param name="propertyName">The name of the property that failed validation.</param>
    /// <param name="errorMessage">The error message.</param>
    public ValidationFailure(string propertyName, string errorMessage)
        : base(propertyName, errorMessage)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="ValidationFailure"/>.
    /// </summary>
    /// <param name="propertyName">The name of the property that failed validation.</param>
    /// <param name="errorMessage">The error message.</param>
    /// <param name="attemptedValue">The property value that caused the failure.</param>
    public ValidationFailure(string propertyName, string errorMessage, object? attemptedValue)
        : base(propertyName, errorMessage, attemptedValue)
    {
    }

    /// <summary>
    /// Gets or sets the custom severity level associated with the failure.
    /// </summary>
    public new Severity Severity
    {
        get => (Severity)base.Severity;
        set => base.Severity = (AotValidation.Severity)value;
    }
}

/// <summary>
/// Drop-in compatible validation result type forwarding to <c>AotValidation</c>.
/// </summary>
[JsonConverter(typeof(ValidationResultJsonConverter))]
public class ValidationResult
{
    private static readonly List<ValidationFailure> EmptyErrors = new(0);

    /// <summary>
    /// Shared valid result instance allocating zero bytes on the happy path.
    /// </summary>
    public static ValidationResult Valid { get; } = new(EmptyErrors, isReadOnly: true);

    private readonly bool _isReadOnly;
    private List<ValidationFailure> _errors;
    private string[]? _ruleSetsExecuted;

    /// <summary>
    /// Creates a valid <see cref="ValidationResult"/>.
    /// </summary>
    public ValidationResult()
    {
        _errors = [];
    }

    /// <summary>
    /// Creates a <see cref="ValidationResult"/> from failures.
    /// </summary>
    /// <param name="failures">The validation failures.</param>
    public ValidationResult(IEnumerable<ValidationFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(failures);
        _errors = CopyNonNull(failures);
    }

    /// <summary>
    /// Creates a new <see cref="ValidationResult"/> by combining several other <see cref="ValidationResult"/> instances.
    /// </summary>
    /// <param name="otherResults">The validation results to combine.</param>
    public ValidationResult(IEnumerable<ValidationResult> otherResults)
    {
        ArgumentNullException.ThrowIfNull(otherResults);

        var errors = new List<ValidationFailure>();
        var ruleSets = new List<string>();
        var seenRuleSets = new HashSet<string>(StringComparer.Ordinal);

        foreach (var result in otherResults.Where(static r => r is not null))
        {
            errors.AddRange(result.Errors.Where(static e => e is not null));

            if (result.RuleSetsExecuted is not null)
            {
                foreach (var ruleSet in result.RuleSetsExecuted.Where(seenRuleSets.Add))
                {
                    ruleSets.Add(ruleSet);
                }
            }
        }

        _errors = errors;
        _ruleSetsExecuted = ruleSets.Count == 0 ? [] : [.. ruleSets];
    }

    private ValidationResult(List<ValidationFailure> failures, bool isReadOnly)
    {
        _errors = failures;
        _isReadOnly = isReadOnly;
    }

    /// <summary>
    /// Gets a value indicating whether validation passed with no errors.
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
            if (_isReadOnly)
            {
                throw new InvalidOperationException("Cannot modify the shared ValidationResult.Valid instance.");
            }

            _errors = CopyNonNull(value);
        }
    }

    /// <summary>
    /// Gets or sets the RuleSets that were executed during the validation run.
    /// </summary>
#pragma warning disable CA1819 // Array property required for FluentValidation 12.2.0 API compatibility.
    public string[]? RuleSetsExecuted
    {
        get => _ruleSetsExecuted;
        set
        {
            if (_isReadOnly)
            {
                throw new InvalidOperationException("Cannot modify the shared ValidationResult.Valid instance.");
            }

            _ruleSetsExecuted = value;
        }
    }
#pragma warning restore CA1819

    /// <summary>
    /// Generates a string representation of the error messages separated by new lines.
    /// </summary>
    public override string ToString() => ToString(Environment.NewLine);

    /// <summary>
    /// Generates a string representation of the error messages separated by the specified separator.
    /// </summary>
    /// <param name="separator">The separator string.</param>
    public string ToString(string? separator)
    {
        if (_errors.Count == 0)
        {
            return string.Empty;
        }

        if (_errors.Count == 1)
        {
            return _errors[0].ErrorMessage ?? string.Empty;
        }

        var messages = new string?[_errors.Count];
        for (var i = 0; i < _errors.Count; i++)
        {
            messages[i] = _errors[i].ErrorMessage;
        }

        return string.Join(separator, messages);
    }

    /// <summary>
    /// Converts the <see cref="ValidationResult"/>'s errors collection into a simple dictionary representation.
    /// </summary>
    /// <returns>A dictionary mapping property names to arrays of error messages.</returns>
    public IDictionary<string, string[]> ToDictionary()
    {
        if (_errors.Count == 0)
        {
            return new Dictionary<string, string[]>(0, StringComparer.Ordinal);
        }

        var grouped = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var error in _errors)
        {
            if (!grouped.TryGetValue(error.PropertyName, out var list))
            {
                list = new List<string>(1);
                grouped.Add(error.PropertyName, list);
            }

            list.Add(error.ErrorMessage);
        }

        var result = new Dictionary<string, string[]>(grouped.Count, StringComparer.Ordinal);
        foreach (var kvp in grouped)
        {
            result.Add(kvp.Key, [.. kvp.Value]);
        }

        return result;
    }

    private static List<ValidationFailure> CopyNonNull(IEnumerable<ValidationFailure> failures)
    {
        return [.. failures.Where(static f => f is not null)];
    }
}
