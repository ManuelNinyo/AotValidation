namespace FluentValidation.Validators;

/// <summary>
/// Defines which mode should be used for email address validation.
/// </summary>
public enum EmailValidationMode
{
    /// <summary>
    /// Uses a regular expression that matches the .NET 4.x <c>EmailAddressAttribute</c> behavior.
    /// </summary>
    Net4xRegex = 0,

    /// <summary>
    /// Uses the simplified ASP.NET Core compatible check (single <c>@</c> not at start or end).
    /// </summary>
    AspNetCoreCompatible = 1,
}
