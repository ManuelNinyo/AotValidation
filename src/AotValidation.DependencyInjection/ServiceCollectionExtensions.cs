using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace AotValidation;

/// <summary>
/// Reflection-free Dependency Injection registration extensions for <see cref="IServiceCollection"/>.
/// Calls with statically resolvable assemblies or marker types are intercepted at compile time
/// by <c>AotValidation.Generator</c> with zero runtime reflection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all validators found in the specified assemblies.
    /// </summary>
    /// <param name="services">The service collection to register validators into.</param>
    /// <param name="assemblies">The assemblies to discover validators from.</param>
    /// <param name="lifetime">The <see cref="ServiceLifetime"/> used for registrations. Defaults to <see cref="ServiceLifetime.Scoped"/>.</param>
    /// <param name="filter">Optional predicate to filter discovered validators.</param>
    /// <param name="includeInternalTypes">Whether internal validator types should be registered. Defaults to <see langword="false"/>.</param>
    /// <returns>The updated <see cref="IServiceCollection"/>.</returns>
    public static IServiceCollection AddValidatorsFromAssemblies(
        this IServiceCollection services,
        IEnumerable<Assembly> assemblies,
        ServiceLifetime lifetime = ServiceLifetime.Scoped,
        Func<AssemblyScanner.AssemblyScanResult, bool>? filter = null,
        bool includeInternalTypes = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);
        _ = lifetime;
        _ = filter;
        _ = includeInternalTypes;

        throw CreateNotInterceptedException(nameof(AddValidatorsFromAssemblies));
    }

    /// <summary>
    /// Registers all validators found in the specified assembly.
    /// </summary>
    /// <param name="services">The service collection to register validators into.</param>
    /// <param name="assembly">The assembly to discover validators from.</param>
    /// <param name="lifetime">The <see cref="ServiceLifetime"/> used for registrations. Defaults to <see cref="ServiceLifetime.Scoped"/>.</param>
    /// <param name="filter">Optional predicate to filter discovered validators.</param>
    /// <param name="includeInternalTypes">Whether internal validator types should be registered. Defaults to <see langword="false"/>.</param>
    /// <returns>The updated <see cref="IServiceCollection"/>.</returns>
    public static IServiceCollection AddValidatorsFromAssembly(
        this IServiceCollection services,
        Assembly assembly,
        ServiceLifetime lifetime = ServiceLifetime.Scoped,
        Func<AssemblyScanner.AssemblyScanResult, bool>? filter = null,
        bool includeInternalTypes = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assembly);
        _ = lifetime;
        _ = filter;
        _ = includeInternalTypes;

        throw CreateNotInterceptedException(nameof(AddValidatorsFromAssembly));
    }

#pragma warning disable RS0026 // Matches FluentValidation ServiceCollectionExtensions API (distinct generic arities: <T> vs Type).
    /// <summary>
    /// Registers all validators found in the assembly containing <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">A marker type whose containing assembly is scanned at compile time.</typeparam>
    /// <param name="services">The service collection to register validators into.</param>
    /// <param name="lifetime">The <see cref="ServiceLifetime"/> used for registrations. Defaults to <see cref="ServiceLifetime.Scoped"/>.</param>
    /// <param name="filter">Optional predicate to filter discovered validators.</param>
    /// <param name="includeInternalTypes">Whether internal validator types should be registered. Defaults to <see langword="false"/>.</param>
    /// <returns>The updated <see cref="IServiceCollection"/>.</returns>
    public static IServiceCollection AddValidatorsFromAssemblyContaining<T>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Scoped,
        Func<AssemblyScanner.AssemblyScanResult, bool>? filter = null,
        bool includeInternalTypes = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        _ = lifetime;
        _ = filter;
        _ = includeInternalTypes;

        throw CreateNotInterceptedException($"{nameof(AddValidatorsFromAssemblyContaining)}<{typeof(T).Name}>");
    }

    /// <summary>
    /// Registers all validators found in the assembly containing the specified <paramref name="type"/>.
    /// </summary>
    /// <param name="services">The service collection to register validators into.</param>
    /// <param name="type">A marker type whose containing assembly is scanned at compile time.</param>
    /// <param name="lifetime">The <see cref="ServiceLifetime"/> used for registrations. Defaults to <see cref="ServiceLifetime.Scoped"/>.</param>
    /// <param name="filter">Optional predicate to filter discovered validators.</param>
    /// <param name="includeInternalTypes">Whether internal validator types should be registered. Defaults to <see langword="false"/>.</param>
    /// <returns>The updated <see cref="IServiceCollection"/>.</returns>
    public static IServiceCollection AddValidatorsFromAssemblyContaining(
        this IServiceCollection services,
        Type type,
        ServiceLifetime lifetime = ServiceLifetime.Scoped,
        Func<AssemblyScanner.AssemblyScanResult, bool>? filter = null,
        bool includeInternalTypes = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(type);
        _ = lifetime;
        _ = filter;
        _ = includeInternalTypes;

        throw CreateNotInterceptedException(nameof(AddValidatorsFromAssemblyContaining));
    }
#pragma warning restore RS0026

    private static InvalidOperationException CreateNotInterceptedException(string methodName)
        => new(
            $"Call to 'ServiceCollectionExtensions.{methodName}' was not intercepted by AotValidation.Generator. " +
            "Ensure AotValidation.Generator is referenced and check for AOTV002 diagnostics.");
}
