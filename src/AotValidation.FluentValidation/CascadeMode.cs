#pragma warning disable CA1027 // Values Continue=0 and Stop=2 match FluentValidation 12.2.0 and are not bit flags.
namespace FluentValidation;

/// <summary>
/// Specifies how rules should cascade when one fails.
/// </summary>
public enum CascadeMode
{
    /// <summary>
    /// When a rule/validator fails, execution continues to the next rule/validator.
    /// </summary>
    Continue = 0,

    /// <summary>
    /// When a rule/validator fails, validation is stopped for the current rule/validator.
    /// </summary>
    Stop = 2,
}
