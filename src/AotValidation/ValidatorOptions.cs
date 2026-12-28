#pragma warning disable MA0048 // ValidatorOptions and ValidatorConfiguration are paired configuration types.
using AotValidation.Results;

namespace AotValidation;

/// <summary>
/// Global validator configuration options compatible with FluentValidation.
/// </summary>
public static class ValidatorOptions
{
    /// <summary>
    /// Gets the global validator configuration.
    /// </summary>
    public static ValidatorConfiguration Global { get; } = new();
}

/// <summary>
/// Configuration options for validators.
/// </summary>
public class ValidatorConfiguration
{
    /// <summary>
    /// Gets or sets the default class-level cascade mode for validators.
    /// </summary>
    public CascadeMode DefaultClassLevelCascadeMode { get; set; } = CascadeMode.Continue;

    /// <summary>
    /// Gets or sets the default rule-level cascade mode for validators.
    /// </summary>
    public CascadeMode DefaultRuleLevelCascadeMode { get; set; } = CascadeMode.Continue;

    /// <summary>
    /// Gets or sets the default severity level for validation failures.
    /// </summary>
    public Severity Severity { get; set; } = Severity.Error;

    /// <summary>
    /// Gets or sets a hook invoked whenever a <see cref="ValidationFailure"/> is created.
    /// </summary>
    public Func<ValidationFailure, object?, object?, object?, object?, ValidationFailure>? OnFailureCreated { get; set; }
}
