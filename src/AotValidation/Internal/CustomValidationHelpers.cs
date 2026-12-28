using System.ComponentModel;
using AotValidation.Results;

namespace AotValidation.Internal;

/// <summary>
/// Internal runtime helpers invoked by generated interceptors for <c>Custom</c> and context-aware <c>Must</c> rules.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class CustomValidationHelpers
{
    /// <summary>
    /// Rents a thread-local reusable <see cref="ValidationContext{T}"/> to keep happy-path validation allocation-free.
    /// </summary>
    public static ValidationContext<T> RentContext<T>(T instance, string propertyPath, string displayName)
    {
        var context = ContextPool<T>.Cached;
        if (context is not null)
        {
            ContextPool<T>.Cached = null;
            context.Initialize(instance, propertyPath, displayName);
            return context;
        }

        context = new ValidationContext<T>(instance);
        context.Initialize(instance, propertyPath, displayName);
        return context;
    }

    /// <summary>
    /// Returns a rented <see cref="ValidationContext{T}"/> to the thread-local pool and merges any recorded failures into <paramref name="errors"/>.
    /// </summary>
    public static void ReturnContext<T>(ValidationContext<T> context, ref List<ValidationFailure>? errors)
    {
        ArgumentNullException.ThrowIfNull(context);
        var contextErrors = context.DetachErrorsAndReset();
        ContextPool<T>.Cached = context;

        if (contextErrors is null || contextErrors.Count == 0)
        {
            return;
        }

        if (errors is null)
        {
            errors = contextErrors;
        }
        else
        {
            errors.AddRange(contextErrors);
        }
    }

    /// <summary>
    /// Returns a rented <see cref="ValidationContext{T}"/> to the thread-local pool and returns any recorded failures.
    /// </summary>
    public static List<ValidationFailure>? ReturnContextAndTakeErrors<T>(ValidationContext<T> context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var contextErrors = context.DetachErrorsAndReset();
        ContextPool<T>.Cached = context;
        return contextErrors;
    }

    private static class ContextPool<T>
    {
        [ThreadStatic]
        public static ValidationContext<T>? Cached;
    }
}
