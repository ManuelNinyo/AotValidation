#pragma warning disable CA1040, MA0048 // Marker rule builder interfaces mirror FluentValidation API.
namespace FluentValidation;

/// <summary>
/// Drop-in FluentValidation-compatible rule builder interface.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type being validated.</typeparam>
public interface IRuleBuilder<T, out TProperty> : AotValidation.IRuleBuilder<T, TProperty>
{
}

/// <summary>
/// Drop-in FluentValidation-compatible initial rule builder interface returned by <c>RuleFor</c>.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type being validated.</typeparam>
public interface IRuleBuilderInitial<T, TProperty> : IRuleBuilder<T, TProperty>, AotValidation.IRuleBuilderInitial<T, TProperty>
{
}

/// <summary>
/// Drop-in FluentValidation-compatible rule builder options interface for chaining validators and options.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type being validated.</typeparam>
public interface IRuleBuilderOptions<T, TProperty> : IRuleBuilder<T, TProperty>, AotValidation.IRuleBuilderOptions<T, TProperty>
{
}

internal static class BridgeRuleBuilderState
{
    public static IRuleBuilderInitial<T, TProperty> Initial<T, TProperty>() =>
        Builder<T, TProperty>.Shared;

    public static IRuleBuilderOptions<T, TProperty> Options<T, TProperty>() =>
        Builder<T, TProperty>.Shared;

    private sealed class Builder<T, TProperty> : IRuleBuilderInitial<T, TProperty>, IRuleBuilderOptions<T, TProperty>
    {
        public static readonly Builder<T, TProperty> Shared = new();
    }
}
