#pragma warning disable MA0048 // ValidatorOptions and ValidatorConfiguration are paired FluentValidation configuration types.
using FluentValidation.Results;

namespace FluentValidation;

/// <summary>
/// Global configuration options for FluentValidation-compatible validators.
/// </summary>
public static class ValidatorOptions
{
    /// <summary>
    /// Global configuration settings.
    /// </summary>
    public static ValidatorConfiguration Global { get; } = new();
}

/// <summary>
/// Configuration options for validators.
/// </summary>
public sealed class ValidatorConfiguration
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
    /// Gets or sets a global hook invoked when a <see cref="ValidationFailure"/> is created.
    /// </summary>
    public Func<ValidationFailure, object?, object?, object?, object?, ValidationFailure>? OnFailureCreated { get; set; }
}
