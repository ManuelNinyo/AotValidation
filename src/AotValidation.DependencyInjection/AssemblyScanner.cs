using System.Diagnostics.CodeAnalysis;

namespace AotValidation;

/// <summary>
/// Provides AOT-safe scan result metadata for compile-time validator discovery.
/// </summary>
public static class AssemblyScanner
{
    /// <summary>
    /// Represents a discovered validator and the validator interface it implements.
    /// </summary>
    [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Preserves FluentValidation AssemblyScanner.AssemblyScanResult API compatibility.")]
    public sealed class AssemblyScanResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AssemblyScanResult"/> class.
        /// </summary>
        /// <param name="interfaceType">The <see cref="IValidator{T}"/> interface type implemented by the validator.</param>
        /// <param name="validatorType">The concrete validator type.</param>
        public AssemblyScanResult(Type interfaceType, Type validatorType)
        {
            ArgumentNullException.ThrowIfNull(interfaceType);
            ArgumentNullException.ThrowIfNull(validatorType);
            InterfaceType = interfaceType;
            ValidatorType = validatorType;
        }

        /// <summary>
        /// Gets the <see cref="IValidator{T}"/> interface type implemented by the validator.
        /// </summary>
        public Type InterfaceType { get; }

        /// <summary>
        /// Gets the concrete validator type.
        /// </summary>
        public Type ValidatorType { get; }
    }
}
