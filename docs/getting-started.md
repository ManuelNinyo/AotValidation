# Getting Started & Configuration

This guide explains how to install, configure, and use **AotValidation** with **zero reflection**, **0-byte happy-path allocations**, and full **Native AOT & trimming compatibility** on `net8.0`, `net9.0`, and `net10.0`.

## Packages

| Package | NuGet ID | Purpose |
| --- | --- | --- |
| Core runtime + generator | `AotValidation` | Core `AbstractValidator<T>`, `ValidationResult`, built-in rules, bundled `AotValidation.Generator`, and `buildTransitive/AotValidation.props`. |
| Dependency Injection | `AotValidation.DependencyInjection` | Reflection-free `AddValidatorsFrom*` extensions backed by compile-time source generation. |
| FluentValidation Bridge | `AotValidation.Bridge` | Optional drop-in compatibility layer using `FluentValidation.*` namespaces. Do **not** install alongside the official `FluentValidation` package. |

## 1. Install

```bash
# Core library (includes the Roslyn source generator automatically)
dotnet add package AotValidation

# Optional: reflection-free Dependency Injection registration
dotnet add package AotValidation.DependencyInjection
```

No extra MSBuild configuration is required when consuming the NuGet package: `buildTransitive/AotValidation.props` automatically enables the `AotValidation.Generated` interceptor namespace:

```xml
<Project>
  <PropertyGroup>
    <InterceptorsNamespaces>$(InterceptorsNamespaces);AotValidation.Generated</InterceptorsNamespaces>
    <InterceptorsPreviewNamespaces>$(InterceptorsPreviewNamespaces);AotValidation.Generated</InterceptorsPreviewNamespaces>
  </PropertyGroup>
</Project>
```

> **Source project references:** If you reference `src/AotValidation/AotValidation.csproj` directly inside a monorepo instead of via NuGet, import `buildTransitive/AotValidation.props` and reference `AotValidation.Generator` with `OutputItemType="Analyzer" ReferenceOutputAssembly="false"`. See [`samples/AotValidation.Sample.Aot/AotValidation.Sample.Aot.csproj`](https://github.com/ManuelNinyo/AotValidation/blob/main/samples/AotValidation.Sample.Aot/AotValidation.Sample.Aot.csproj) for a minimal example.

## 2. Write and Call a Validator

Define a concrete validator inheriting from `AbstractValidator<T>` and invoke `Validate` or `ValidateAndThrow`:

```csharp
using AotValidation;

public sealed class Order
{
    public string? CustomerName { get; set; }
    public string? ReferenceCode { get; set; }
    public int Quantity { get; set; }
}

public sealed class OrderValidator : AbstractValidator<Order>
{
    public OrderValidator()
    {
        RuleFor(o => o.CustomerName).NotNull().NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(o => o.ReferenceCode).NotEmpty();
        RuleFor(o => o.Quantity).GreaterThan(0);
    }
}

var validator = new OrderValidator();
var result = validator.Validate(new Order
{
    CustomerName = "Ada Lovelace",
    ReferenceCode = "ORD-2026-001",
    Quantity = 3,
});
```

At compile time, `AotValidation.Generator` emits a static validation method and a C# Interceptor (`[InterceptsLocation]`) that replaces `validator.Validate(...)` and `validator.ValidateAndThrow(...)` with a direct static call. When all rules pass, `ValidationResult.Valid` is returned with **0 bytes allocated**.

### Formatting, Cascading, Predicates & Advanced Rules

Milestone 2 (`v0.2.0`) adds string/format validators, numeric precision and enum rules, stateless predicates, custom messages/severity/state, cascading, and dependent rules — all lowered at compile time with 0-byte happy-path allocations:

```csharp
using System.Text.RegularExpressions;
using AotValidation;

public enum OrderStatus { Draft, Confirmed, Shipped }

public sealed partial class CheckoutValidator : AbstractValidator<Checkout>
{
    [GeneratedRegex(@"^ORD-\d{4}-\d{3}$")]
    private static partial Regex ReferencePattern();

    public CheckoutValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Continue;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .WithMessage("'{PropertyName}' must be a valid email.")
            .WithErrorCode("EMAIL_INVALID");

        RuleFor(x => x.ReferenceCode)
            .Matches(ReferencePattern())
            .DependentRules(() =>
            {
                RuleFor(x => x.Total)
                    .PrecisionScale(10, 2, ignoreTrailingZeros: true)
                    .Must(total => total > 0m)
                    .WithSeverity(Severity.Error);
            });

        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.CardNumber).CreditCard();
    }
}
```

> **Lazy failure formatting:** `MessageFormatter`, `WithMessage`, `WithState`, `WithSeverity`, and `OnFailure` are only evaluated when a rule actually fails.

## 3. AOT-Safe JSON Serialization

`ValidationResult` and `ValidationFailure` include reflection-free `System.Text.Json` converters (`ValidationResultJsonConverter`, `ValidationFailureJsonConverter`) and a source-generated `AotValidationJsonSerializerContext` (and `FluentValidationJsonSerializerContext` in `AotValidation.Bridge`):

```csharp
using System.Text.Json;
using AotValidation.Results;

string json = JsonSerializer.Serialize(
    result,
    AotValidationJsonSerializerContext.Default.ValidationResult);

ValidationResult? roundTripped = JsonSerializer.Deserialize(
    json,
    AotValidationJsonSerializerContext.Default.ValidationResult);
```

## 4. Dependency Injection (Reflection-Free)

Install `AotValidation.DependencyInjection` and call any of the supported `ServiceCollectionExtensions` methods with a **statically resolvable** assembly or marker type:

```csharp
using AotValidation;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

// Recommended: marker type is always known at compile time
services.AddValidatorsFromAssemblyContaining<OrderValidator>();

// Also supported (when statically resolvable):
// services.AddValidatorsFromAssemblyContaining(typeof(OrderValidator));
// services.AddValidatorsFromAssembly(typeof(OrderValidator).Assembly);
// services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
// services.AddValidatorsFromAssemblies([typeof(OrderValidator).Assembly]);
```

Optional parameters match FluentValidation `12.2.0`:
- `lifetime`: `ServiceLifetime.Scoped` (default), `Singleton`, or `Transient`.
- `filter`: `Func<AssemblyScanner.AssemblyScanResult, bool>?` predicate.
- `includeInternalTypes`: `bool` (default `false`).

Each discovered validator is registered as its concrete type, `IValidator<T>`, and non-generic `IValidator`. Calls to `IValidator<T>.Validate(...)` and `ValidateAndThrow(...)` dispatch through a zero-reflection static table (`ValidatorDispatcher`).

## 5. Native AOT & Trimming Configuration

Enable Native AOT and trimming analyzers in your application `.csproj`:

```xml
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
  <PublishAot>true</PublishAot>
  <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
</PropertyGroup>
```

Publish your native executable:

```bash
dotnet publish -c Release -r linux-x64   # or win-x64 / osx-arm64
```

All three runtime packages (`AotValidation`, `AotValidation.DependencyInjection`, `AotValidation.Bridge`) set `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`.

## 6. Compiler Diagnostics

| ID | Severity | Meaning | How to Fix |
| --- | --- | --- | --- |
| `AOTV001` | Warning | Unsupported rule expression (e.g., non-member lambda, unsupported rule method, non-constant argument) or non-interceptable `Validate` / `ValidateAndThrow` call site (e.g., abstract base type, `dynamic`, unbacked `IValidator<T>`). | Use a concrete, source-defined `AbstractValidator<T>` with supported rules and compile-time constant arguments (or register validators via `AddValidatorsFrom*`). |
| `AOTV002` | Warning | Dynamic `AddValidatorsFrom*` registration (e.g., runtime `Assembly` or `Type` variable) cannot be resolved at compile time. | Replace with `AddValidatorsFromAssemblyContaining<T>()`, `typeof(T)`, `typeof(T).Assembly`, or `Assembly.GetExecutingAssembly()`. |
| `AOTV003` | Warning | `Must` or `Custom` lambda captures dynamic runtime state (`this`, constructor parameters, or outer local variables) incompatible with static lowering. | Use a stateless/static lambda or an accessible static method group that reads only its parameters (`value`, `instance`, `context`) or `static` constants/fields. |

> Tip: Keep `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` enabled in CI so `AOTV001`, `AOTV002`, and `AOTV003` catch non-AOT-safe code at build time instead of runtime.

## Next Steps

- [Migrating from FluentValidation](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/migration-from-fluentvalidation.md)
- [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md)
- [Security & Code Quality Strategy](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/security-and-quality.md)
