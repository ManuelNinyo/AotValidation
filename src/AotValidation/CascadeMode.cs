#pragma warning disable CA1027 // CascadeMode values 0 and 2 match FluentValidation 12.x and are not bit flags.
namespace AotValidation;

/// <summary>
/// Specifies how rules should cascade when one fails.
/// </summary>
public enum CascadeMode
{
    /// <summary>
    /// When a rule or validator fails, execution continues to the next rule or validator.
    /// </summary>
    Continue = 0,

    /// <summary>
    /// When a rule or validator fails, execution stops for the current rule or validator.
    /// </summary>
    Stop = 2,
}
