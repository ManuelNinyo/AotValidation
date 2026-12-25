# Migrating from FluentValidation to AotValidation

This guide helps you migrate an existing **FluentValidation `12.2.0`** codebase to **AotValidation** for zero-reflection, Native AOT-compatible validation.

> **Disclaimer:** AotValidation is an independent open-source project and is not affiliated with, sponsored by, or endorsed by FluentValidation.

## Choose Your Migration Path

### Option A — Direct Migration (`AotValidation`) (Recommended for new & refactored code)

1. Replace the package reference:
   ```bash
   dotnet remove package FluentValidation
   dotnet add package AotValidation

   # If you use FluentValidation.DependencyInjectionExtensions:
   dotnet remove package FluentValidation.DependencyInjectionExtensions
   dotnet add package AotValidation.DependencyInjection
   ```
2. Update namespaces from `FluentValidation` to `AotValidation` (and `FluentValidation.Results` to `AotValidation.Results`).
3. Build with `dotnet build -c Release` and address any `AOTV001` or `AOTV002` warnings.

### Option B — Drop-in Compatibility Bridge (`AotValidation.Bridge`)

If you want to keep existing `using FluentValidation;` namespaces while adopting Native AOT incrementally:

1. Remove the official `FluentValidation` package (**do not** reference both packages at the same time):
   ```bash
   dotnet remove package FluentValidation
   dotnet add package AotValidation.Bridge
   ```
2. Keep your existing `AbstractValidator<T>` subclasses and `Validate` / `ValidateAndThrow` calls.
3. Build and inspect any `AOTV001` warnings for rules or call sites not yet supported by the source generator.

## Currently Supported APIs (Milestone 1 — `v0.1.0` / `v0.3.x`)

Current parity with FluentValidation `12.2.0` is **30.6% (`22 / 72` tracked items verified)** — see the live [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md) for the complete roadmap.

### Core Contracts
- `AbstractValidator<T>`, `IValidator<T>`, `IValidator.CanValidateInstancesOfType(Type)`
- `RuleFor(...)`, `Validate(T)`, `ValidateAndThrow(T)`
- `ValidationResult` (`IsValid`, `Errors`, `RuleSetsExecuted`, `ToString()`, `ToDictionary()`, combining constructor, zero-alloc `ValidationResult.Valid` singleton)
- `ValidationFailure` (`PropertyName`, `ErrorMessage`, `AttemptedValue`, `CustomState`, `Severity`, `ErrorCode`, `FormattedMessagePlaceholderValues`)
- `ValidationException` (all constructors and FluentValidation `12.2.0` message formatting)

### Built-in Rules (Statically Lowered, Zero Boxing)
- **Nullability & emptiness:** `NotNull`, `Null`, `NotEmpty`, `Empty` (reference types, value types, nullable structs, `ReadOnlySpan<char>`-based strings, arrays, collections, `IEnumerable`)
- **Length & range:** `Length(min, max)`, `Length(exact)`, `MinimumLength`, `MaximumLength`, `ExactLength`, `InclusiveBetween`, `ExclusiveBetween`
- **Equality & comparison:** `Equal`, `NotEqual` (with optional `IEqualityComparer<T>`), `GreaterThan`, `GreaterThanOrEqualTo`, `LessThan`, `LessThanOrEqualTo` (constant operands, enums, nullable structs, and property-to-property `x => x.OtherProperty`)

### Dependency Injection
- `AddValidatorsFromAssemblyContaining<T>()`
- `AddValidatorsFromAssemblyContaining(typeof(T))`
- `AddValidatorsFromAssembly(assembly)` (statically resolvable)
- `AddValidatorsFromAssemblies(assemblies)` (statically resolvable)
- Supports `ServiceLifetime`, `filter`, and `includeInternalTypes`

## Common Migration Adjustments

### 1. Replace dynamic assembly scanning (`AOTV002`)

```csharp
// Before (dynamic — emits AOTV002)
Assembly target = LoadPluginAssembly();
services.AddValidatorsFromAssembly(target);

// After (statically resolvable — zero reflection)
services.AddValidatorsFromAssemblyContaining<OrderValidator>();
```

### 2. Avoid non-concrete call sites without DI (`AOTV001`)

```csharp
// Emits AOTV001 if no static DI registration is present in the compilation:
IValidator<Order> validator = new OrderValidator();
validator.Validate(order);

// Preferred: concrete validator variable (intercepted directly, 0 B happy path)
var validator = new OrderValidator();
validator.Validate(order);

// Also supported: IValidator<T> resolved from DI after AddValidatorsFromAssemblyContaining<T>()
```

### 3. Keep rule arguments statically known (`AOTV001`)

`MinimumLength`, `MaximumLength`, `ExactLength`, `Length`, and comparison rules expect compile-time constants, accessible static fields/properties, or property-to-property expressions (`x => x.OtherProperty`). Dynamic runtime expressions emit `AOTV001`.

### 4. Explicit `Validate` / `ValidateAndThrow` overrides

If a validator explicitly overrides `Validate(T)` or `ValidateAndThrow(T)`, `AotValidation.Generator` automatically skips interception for that overridden method and does not emit `AOTV001`, so your custom override runs as expected.

## Features Not Yet Migrated

The following areas are tracked in upcoming milestones (see [parity-tracker.md](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md)):
- **`v0.2.0`**: String/format validators (`EmailAddress`, `CreditCard`, `Matches`), `PrecisionScale`, `IsInEnum`, `Must`, `Custom`, `WithMessage`, `MessageFormatter`, `Cascade`, `RuleBuilder` chaining, and `JsonSerializationTests`.
- **`v0.3.0`**: Conditionals (`When`/`Unless`), nested validators (`SetValidator`), `RuleForEach`, `SetInheritanceValidator`, `RuleSet`, `InlineValidator`, and `PreValidate`.
- **`v0.4.0`**: Async validation (`ValidateAsync`, `MustAsync`), localization/`LanguageManager`, `IValidatorDescriptor`, and `TestHelper`.

## Troubleshooting

- **Call was not intercepted at runtime:** Ensure `AotValidation.Generator` is active (automatic via NuGet) and check build output for `AOTV001` or `AOTV002`.
- **Conflict with FluentValidation types:** Ensure the official `FluentValidation` NuGet package is removed when using `AotValidation.Bridge`.
- **Verify Native AOT safety:** Run `dotnet publish -c Release -r <rid>` with `<PublishAot>true</PublishAot>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

## See Also

- [Getting Started & Configuration](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/getting-started.md)
- [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md)
