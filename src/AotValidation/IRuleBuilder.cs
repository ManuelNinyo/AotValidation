#pragma warning disable CA1040, MA0048, S2326 // Marker interfaces required for FluentValidation API compatibility.
namespace AotValidation;

/// <summary>
/// Rule builder interface compatible with FluentValidation.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type.</typeparam>
public interface IRuleBuilder<T, out TProperty>
{
}

/// <summary>
/// Initial rule builder interface returned by <c>RuleFor</c>.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type.</typeparam>
public interface IRuleBuilderInitial<T, out TProperty> : IRuleBuilder<T, TProperty>
{
}

/// <summary>
/// Rule builder options interface allowing fluent rule chaining.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
/// <typeparam name="TProperty">The property type.</typeparam>
public interface IRuleBuilderOptions<T, out TProperty> : IRuleBuilder<T, TProperty>
{
}
