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
        var failure = new ValidationFailure(propertyName, errorMessage, attemptedValue)
        {
            Severity = ValidatorOptions.Global.Severity,
        };
        _ = RecordFailure(ref errors, failure, attemptedValue);
    }

    /// <summary>
    /// Runs <see cref="ValidatorConfiguration.OnFailureCreated"/> if configured and appends the failure to <paramref name="errors"/>.
    /// </summary>
    public static TFailure? RecordFailure<TFailure>(
        ref List<TFailure>? errors,
        TFailure failure,
        object? attemptedValue)
        where TFailure : ValidationFailure
    {
        var hook = ValidatorOptions.Global.OnFailureCreated;
        if (hook is not null)
        {
            if (hook(failure, null, attemptedValue, null, null) is TFailure updated)
            {
                failure = updated;
            }
            else
            {
                return null;
            }
        }

        errors ??= new List<TFailure>(4);
        errors.Add(failure);
        return failure;
    }

    /// <summary>
    /// Lazily formats a custom error message template with standard property placeholders.
    /// </summary>
    public static string FormatMessage(
        string template,
        string propertyName,
        object? propertyValue,
        string propertyPath)
    {
        var formatter = new MessageFormatter();
        formatter.AppendPropertyName(propertyName);
        formatter.AppendPropertyValue(propertyValue);
        formatter.AppendArgument(MessageFormatter.PropertyPath, propertyPath);
        return formatter.BuildMessage(template);
    }

    /// <summary>
    /// Lazily formats a custom error message template with standard property placeholders and one extra argument.
    /// </summary>
    public static string FormatMessage(
        string template,
        string propertyName,
        object? propertyValue,
        string propertyPath,
        string arg1Name,
        object? arg1Value)
    {
        var formatter = new MessageFormatter();
        formatter.AppendPropertyName(propertyName);
        formatter.AppendPropertyValue(propertyValue);
        formatter.AppendArgument(MessageFormatter.PropertyPath, propertyPath);
        formatter.AppendArgument(arg1Name, arg1Value);
        return formatter.BuildMessage(template);
    }

    /// <summary>
    /// Lazily formats a custom error message template with standard property placeholders and two extra arguments.
    /// </summary>
    public static string FormatMessage(
        string template,
        string propertyName,
        object? propertyValue,
        string propertyPath,
        string arg1Name,
        object? arg1Value,
        string arg2Name,
        object? arg2Value)
    {
        var formatter = new MessageFormatter();
        formatter.AppendPropertyName(propertyName);
        formatter.AppendPropertyValue(propertyValue);
        formatter.AppendArgument(MessageFormatter.PropertyPath, propertyPath);
        formatter.AppendArgument(arg1Name, arg1Value);
        formatter.AppendArgument(arg2Name, arg2Value);
        return formatter.BuildMessage(template);
    }

    /// <summary>
    /// Lazily formats a custom error message template with standard property placeholders and three extra arguments.
    /// </summary>
    public static string FormatMessage(
        string template,
        string propertyName,
        object? propertyValue,
        string propertyPath,
        string arg1Name,
        object? arg1Value,
        string arg2Name,
        object? arg2Value,
        string arg3Name,
        object? arg3Value)
    {
        var formatter = new MessageFormatter();
        formatter.AppendPropertyName(propertyName);
        formatter.AppendPropertyValue(propertyValue);
        formatter.AppendArgument(MessageFormatter.PropertyPath, propertyPath);
        formatter.AppendArgument(arg1Name, arg1Value);
        formatter.AppendArgument(arg2Name, arg2Value);
        formatter.AppendArgument(arg3Name, arg3Value);
        return formatter.BuildMessage(template);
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
