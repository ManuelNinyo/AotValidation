using System.Diagnostics.CodeAnalysis;

namespace AotValidation.Internal;

/// <summary>
/// Zero-reflection static dispatch registry used by DI-resolved <see cref="IValidator{T}"/> instances
/// to execute source-generated validation logic without runtime reflection or allocations.
/// </summary>
public static class ValidatorDispatcher
{
    /// <summary>
    /// Registers a source-generated validation delegate for a concrete validator type.
    /// </summary>
    /// <typeparam name="TModel">The model type being validated.</typeparam>
    /// <typeparam name="TResult">The validation result type.</typeparam>
    /// <param name="validatorType">The concrete validator runtime type.</param>
    /// <param name="validate">The compiled static validation delegate.</param>
    public static void Register<TModel, TResult>(Type validatorType, Func<TModel, TResult> validate)
    {
        ArgumentNullException.ThrowIfNull(validatorType);
        ArgumentNullException.ThrowIfNull(validate);
        Cache<TModel, TResult>.RegisterCore(validatorType, validate);
    }

    /// <summary>
    /// Attempts to validate <paramref name="instance"/> using a registered static delegate for <paramref name="validatorType"/>.
    /// </summary>
    /// <typeparam name="TModel">The model type being validated.</typeparam>
    /// <typeparam name="TResult">The validation result type.</typeparam>
    /// <param name="validatorType">The runtime type of the concrete validator instance.</param>
    /// <param name="instance">The model instance to validate.</param>
    /// <param name="result">When this method returns <see langword="true"/>, contains the validation result.</param>
    /// <returns><see langword="true"/> if a static validation delegate was found; otherwise, <see langword="false"/>.</returns>
    public static bool TryValidate<TModel, TResult>(
        Type validatorType,
        TModel instance,
        [NotNullWhen(true)] out TResult? result)
    {
        return Cache<TModel, TResult>.TryValidateCore(validatorType, instance, out result);
    }

#pragma warning disable S2743 // Per-closed-generic static dispatch table avoids boxing and dictionary lookups.
    private static class Cache<TModel, TResult>
    {
#if NET9_0_OR_GREATER
        private static readonly Lock SyncRoot = new();
#else
        private static readonly object SyncRoot = new();
#endif
        private static volatile Entry[] s_entries = [];

        public static void RegisterCore(Type validatorType, Func<TModel, TResult> validate)
        {
            lock (SyncRoot)
            {
                var current = s_entries;
                for (var i = 0; i < current.Length; i++)
                {
                    if (ReferenceEquals(current[i].ValidatorType, validatorType))
                    {
                        if (ReferenceEquals(current[i].Validate, validate))
                        {
                            return;
                        }

                        var replaced = new Entry[current.Length];
                        Array.Copy(current, replaced, current.Length);
                        replaced[i] = new Entry(validatorType, validate);
                        s_entries = replaced;
                        return;
                    }
                }

                var updated = new Entry[current.Length + 1];
                Array.Copy(current, updated, current.Length);
                updated[current.Length] = new Entry(validatorType, validate);
                s_entries = updated;
            }
        }

        public static bool TryValidateCore(
            Type validatorType,
            TModel instance,
            [NotNullWhen(true)] out TResult? result)
        {
            var entries = s_entries;
            for (var i = 0; i < entries.Length; i++)
            {
                if (ReferenceEquals(entries[i].ValidatorType, validatorType))
                {
                    result = entries[i].Validate(instance)!;
                    return true;
                }
            }

            result = default;
            return false;
        }

        private readonly record struct Entry(Type ValidatorType, Func<TModel, TResult> Validate);
    }
#pragma warning restore S2743
}
