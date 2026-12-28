namespace AotValidation;

/// <summary>
/// Defines which algorithm should be used to validate email addresses.
/// </summary>
public enum EmailValidationMode
{
    /// <summary>
    /// Uses a regular expression matching the legacy .NET 4.x EmailAddressAttribute behavior.
    /// </summary>
#pragma warning disable S1133 // Obsolete attribute preserved for FluentValidation API parity.
    [Obsolete("Regex-based email validation is not recommended and is non-compliant with the latest RFC standards. Use AspNetCoreCompatible instead.")]
#pragma warning restore S1133
    Net4xRegex = 0,

    /// <summary>
    /// Uses the simplified ASP.NET Core EmailAddressAttribute check: value contains a single '@' not at the start or end.
    /// </summary>
    AspNetCoreCompatible = 1,
}
