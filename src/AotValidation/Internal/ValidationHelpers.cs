using System.Runtime.CompilerServices;
using AotValidation.Results;

namespace AotValidation.Internal;

/// <summary>
/// Zero-allocation helper routines invoked by generated interceptor code.
/// </summary>
public static class ValidationHelpers
{
    /// <summary>
    /// Checks whether a string is null, empty, or contains only whitespace using spans.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNullOrWhiteSpace(string? value)
    {
        return value is null || value.AsSpan().IsWhiteSpace();
    }

    /// <summary>
    /// Checks whether a string satisfies a minimum length constraint (null strings pass, matching FluentValidation).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsMinimumLength(string? value, int minLength)
    {
        return value is not null && value.AsSpan().Length < minLength;
    }

    /// <summary>
    /// Checks whether a string satisfies a maximum length constraint (null strings pass, matching FluentValidation).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool FailsMaximumLength(string? value, int maxLength)
    {
        return value is not null && value.AsSpan().Length > maxLength;
    }

    /// <summary>
    /// Lazily allocates a failure list only when the first failure occurs.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AddFailure(ref List<ValidationFailure>? errors, string propertyName, string errorMessage, object? attemptedValue)
    {
        errors ??= new List<ValidationFailure>(4);
        errors.Add(new ValidationFailure(propertyName, errorMessage, attemptedValue));
    }

    /// <summary>
    /// Returns the shared valid result when <paramref name="errors"/> is null, allocating 0 bytes on the happy path.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValidationResult ToResult(List<ValidationFailure>? errors)
    {
        return errors is null ? ValidationResult.Valid : new ValidationResult(errors, copyList: false);
    }
}
