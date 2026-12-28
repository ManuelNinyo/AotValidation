using System.Text.Json.Serialization;

namespace FluentValidation.Results;

/// <summary>
/// Source-generated, Native AOT-safe <see cref="JsonSerializerContext"/> for bridge <see cref="ValidationResult"/> and <see cref="ValidationFailure"/>.
/// </summary>
[JsonSerializable(typeof(ValidationResult))]
[JsonSerializable(typeof(ValidationFailure))]
public sealed partial class FluentValidationJsonSerializerContext : JsonSerializerContext
{
}
