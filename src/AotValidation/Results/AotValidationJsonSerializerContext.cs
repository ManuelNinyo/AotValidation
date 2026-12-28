using System.Text.Json.Serialization;

namespace AotValidation.Results;

/// <summary>
/// Source-generated, Native AOT-safe <see cref="JsonSerializerContext"/> for <see cref="ValidationResult"/> and <see cref="ValidationFailure"/>.
/// </summary>
[JsonSerializable(typeof(ValidationResult))]
[JsonSerializable(typeof(ValidationFailure))]
public sealed partial class AotValidationJsonSerializerContext : JsonSerializerContext
{
}
