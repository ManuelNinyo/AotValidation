namespace FluentValidation;

/// <summary>
/// Specifies the severity of a validation rule failure.
/// </summary>
public enum Severity
{
    /// <summary>An error severity.</summary>
    Error = 0,

    /// <summary>A warning severity.</summary>
    Warning = 1,

    /// <summary>An informational severity.</summary>
    Info = 2,
}
