#pragma warning disable MA0048 // Bridge file mirrors FluentValidation.AbstractValidator<T>.
using System.Linq.Expressions;
using FluentValidation.Results;

namespace FluentValidation;

/// <summary>
/// Drop-in FluentValidation-compatible validator base class intercepted by <c>AotValidation.Generator</c>.
/// </summary>
public abstract class AbstractValidator<T>
{
    /// <summary>Defines a validation rule for a property.</summary>
    protected static AotValidation.IRuleBuilderInitial<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return BridgeRuleBuilder<T, TProperty>.Shared;
    }

    /// <summary>Validates the specified instance.</summary>
    public virtual ValidationResult Validate(T instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (AotValidation.Internal.ValidatorDispatcher.TryValidate<T, ValidationResult>(GetType(), instance, out var result))
        {
            return result;
        }

        throw new InvalidOperationException(
            $"Call to '{GetType().Name}.Validate({typeof(T).Name})' was not intercepted by AotValidation.Generator.");
    }

    private sealed class BridgeRuleBuilder<TModel, TProp> : AotValidation.IRuleBuilderInitial<TModel, TProp>
    {
        public static readonly BridgeRuleBuilder<TModel, TProp> Shared = new();
    }
}
