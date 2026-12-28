# Incompatibilities & Limitations

**AotValidation** achieves **zero reflection**, **0-byte happy-path allocations**, and **full Native AOT & trimming compatibility** by analyzing validators at compile time with Roslyn Incremental Source Generators and rewriting `Validate` / `ValidateAndThrow` calls via C# Interceptors.

Because of this architecture, certain dynamic FluentValidation patterns are **fundamentally incompatible by design** and will never be supported under Native AOT. This document clearly separates **permanent incompatibilities** from **features not yet implemented on the roadmap**.

> **Disclaimer:** AotValidation is an independent open-source project and is not affiliated with, sponsored by, or endorsed by FluentValidation.

---

## 1. Incompatible by Design (Permanent)

These patterns rely on runtime reflection, expression-tree compilation, dynamic IL emission, or runtime state closures that contradict Native AOT and compile-time interception.

### 1.1 Runtime-Constructed Rules & Dynamic Expressions (`AOTV001`)

`AotValidation.Generator` must statically inspect `RuleFor(...)` property selectors, rule chains, and rule arguments inside a concrete `AbstractValidator<T>` constructor at build time.

- **Incompatible:** Dynamically constructed `Expression<Func<T, TProperty>>` trees, helper methods that build rules at runtime from metadata/configuration, non-member property selectors, or runtime-computed rule arguments (e.g., passing a non-constant variable to `MinimumLength(n)` or `Matches(pattern)`).
- **Diagnostic:** `AOTV001` (Warning).

```csharp
// ❌ Incompatible: dynamic expression tree and runtime-only rule arguments (emits AOTV001)
public sealed class DynamicValidator : AbstractValidator<Customer>
{
    public DynamicValidator(int minLength, Expression<Func<Customer, string?>> selector)
    {
        RuleFor(selector).MinimumLength(minLength);
    }
}

// ✅ Compatible: statically known member selector and compile-time constant / static argument
public sealed class CustomerValidator : AbstractValidator<Customer>
{
    private const int MinNameLength = 2;

    public CustomerValidator()
    {
        RuleFor(c => c.Name).MinimumLength(MinNameLength);
    }
}
```

### 1.2 Non-Interceptable `Validate` / `ValidateAndThrow` Call Sites (`AOTV001`)

C# Interceptors rewrite call sites based on the static receiver type known to the compiler.

- **Incompatible:**
  - Invoking `Validate` / `ValidateAndThrow` through `dynamic`, reflection (`MethodInfo.Invoke`), or an abstract base reference (`AbstractValidator<T>`).
  - Invoking `IValidator<T>.Validate(...)` without a statically intercepted `AddValidatorsFrom*` DI registration in the same compilation.
  - Validators defined dynamically at runtime or loaded from external assemblies not visible to the source generator.
- **Diagnostic:** `AOTV001` (Warning).

```csharp
// ❌ Incompatible: abstract receiver or dynamic call site (emits AOTV001)
AbstractValidator<Order> validator = new OrderValidator();
validator.Validate(order);

// ✅ Compatible: concrete validator type (direct static interceptor, 0 B happy path)
var validator = new OrderValidator();
validator.Validate(order);

// ✅ Also compatible: IValidator<T> resolved from DI after AddValidatorsFromAssemblyContaining<T>()
services.AddValidatorsFromAssemblyContaining<OrderValidator>();
```

### 1.3 Stateful / Capturing Lambdas in `Must`, `Custom`, and Option Delegates (`AOTV003` / `AOTV001`)

To eliminate closure allocations and emit standalone static validation methods, lambdas passed to `Must`, `Custom`, and dynamic option delegates (`WithMessage`, `WithSeverity`, `WithState`, `WithName`, `OnFailure`) must be **stateless**.

- **Incompatible:**
  - Capturing `this`, instance fields/properties, constructor parameters (including injected services like `IRepository`), or outer local variables inside `Must` or `Custom` (**emits `AOTV003`**).
  - Capturing outer locals, constructor parameters, or `this` inside `WithMessage`, `WithSeverity`, `WithState`, `WithName`, or `OnFailure` lambdas (**emits `AOTV001`**).
  - Instance method groups or `async` lambdas in `Must` / `Custom` (**emits `AOTV003` / `AOTV001`**).

```csharp
// ❌ Incompatible: captures constructor parameter / injected dependency (emits AOTV003)
public sealed class OrderValidator : AbstractValidator<Order>
{
    private readonly IOrderPolicy _policy;

    public OrderValidator(IOrderPolicy policy, int maxQuantity)
    {
        _policy = policy;
        RuleFor(o => o.Quantity).Must(q => q <= maxQuantity);
        RuleFor(o => o.Code).Must(code => _policy.IsAllowed(code));
    }
}

// ✅ Compatible: stateless lambda or accessible static method group reading only parameters/constants
public sealed class OrderValidator : AbstractValidator<Order>
{
    public OrderValidator()
    {
        RuleFor(o => o.Quantity).Must((order, q) => q <= order.MaxAllowedQuantity);
        RuleFor(o => o.Code).Must(IsValidCode);
    }

    private static bool IsValidCode(string? code) =>
        !string.IsNullOrWhiteSpace(code) && code.StartsWith("ORD-", StringComparison.Ordinal);
}
```

### 1.4 Dynamic Dependency Injection Assembly Scanning (`AOTV002`)

`AotValidation.DependencyInjection` intercepts `AddValidatorsFrom*` calls at compile time so no runtime `Assembly.GetTypes()` reflection occurs.

- **Incompatible:** Passing a runtime `Assembly` or `Type` variable, an open generic type parameter (`AddValidatorsFromAssemblyContaining<TMarker>()`), or dynamically loaded plugin assemblies (`AssemblyLoadContext.LoadFromAssemblyPath(...)`).
- **Diagnostic:** `AOTV002` (Warning).

```csharp
// ❌ Incompatible: runtime assembly variable cannot be resolved at compile time (emits AOTV002)
Assembly pluginAssembly = LoadPluginAssembly();
services.AddValidatorsFromAssembly(pluginAssembly);

// ✅ Compatible: statically resolvable marker type or assembly
services.AddValidatorsFromAssemblyContaining<OrderValidator>();
services.AddValidatorsFromAssembly(typeof(OrderValidator).Assembly);
services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
```

### 1.5 Reflection & IL-Emit FluentValidation Internals

Low-level FluentValidation extensibility points that rely on runtime reflection or `System.Linq.Expressions.Expression.Compile()` are not supported:

- Custom runtime `IPropertyValidator` / `PropertyValidator<T, TProperty>` pipelines registered dynamically via `SetValidator(IPropertyValidator)`.
- `Expression.Compile()`-based accessors or runtime `MemberInfo` / `LambdaExpression` inspection.
- Reflection-based `AssemblyScanner` scanning over arbitrary runtime assemblies.
- Runtime `Enum.IsDefined` / reflection-based enum metadata (AotValidation generates compile-time `switch` tables and `[Flags]` bitmask helpers instead).
- Reflection-based global resolvers on `ValidatorOptions.Global` (such as custom `PropertyNameResolver`, `DisplayNameResolver`, or `ErrorCodeResolver` delegates that inspect `MemberInfo` / `LambdaExpression` at runtime).

### 1.6 Native AOT `System.Text.Json` Serialization Limitations

`ValidationResultJsonConverter` and `ValidationFailureJsonConverter` (used by `AotValidationJsonSerializerContext` and `FluentValidationJsonSerializerContext`) are completely reflection-free.

Because `ValidationFailure.AttemptedValue`, `ValidationFailure.CustomState`, and values in `ValidationFailure.FormattedMessagePlaceholderValues` are typed as `object?`, the following AOT constraints apply:

- **Built-in AOT-safe value types:** Primitives (`string`, `bool`, numeric types, `char`), `Guid`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `Uri`, `Enum` (serialized as `Int64`), `JsonElement`, `JsonNode`, `IDictionary<string, object?>`, and `IEnumerable` (up to depth `64`).
- **Custom POCOs in `CustomState` / `AttemptedValue`:** If a custom type is not registered in a source-generated `JsonSerializerContext` attached to `JsonSerializerOptions.TypeInfoResolver`, AotValidation **will not** use reflection to inspect its properties and instead falls back to `value.ToString()`.
- **Deserialization of `object?` fields:** `AttemptedValue`, `CustomState`, and dictionary values in `FormattedMessagePlaceholderValues` deserialize as `JsonElement` rather than dynamically reconstructed CLR types.

### 1.7 `AotValidation.Bridge` (`AotValidation.FluentValidation`) Limitations

The drop-in compatibility bridge (`AotValidation.Bridge`) exposes types under the `FluentValidation` and `FluentValidation.Results` namespaces:

- **No side-by-side usage with official `FluentValidation`:** You **cannot** reference both `AotValidation.Bridge` and the official `FluentValidation` NuGet package in the same compilation (causes ambiguous namespace/type collisions).
- **No binary drop-in for precompiled third-party libraries:** Third-party NuGet packages compiled against the official `FluentValidation.dll` assembly identity (e.g., `FluentValidation.AspNetCore` or third-party validator packs) cannot bind to `AotValidation.FluentValidation.dll` without recompiling from source against `AotValidation.Bridge`.

---

## 2. Quick-Reference Matrix

| Pattern / Feature | Diagnostic or Behavior | Recommended AOT-Safe Alternative |
| --- | --- | --- |
| Dynamic `Expression<Func<...>>` or non-constant rule args | `AOTV001` (Warning) | Use compile-time member lambdas (`x => x.Prop`), constants, accessible `static` members, or property-to-property expressions (`x => x.OtherProp`). |
| `Validate` via `dynamic`, reflection, or `AbstractValidator<T>` base ref | `AOTV001` (Warning) | Call on the concrete validator type, or resolve `IValidator<T>` via static `AddValidatorsFrom*` DI registration. |
| Capturing `this`, constructor params, or outer locals in `Must` / `Custom` | `AOTV003` (Warning) | Use stateless/static lambdas or accessible static method groups; pass needed data on the validated model. |
| Capturing outer state in `WithMessage` / `WithSeverity` / `WithState` / `WithName` / `OnFailure` | `AOTV001` (Warning) | Use stateless lambdas taking `(instance)` / `(instance, value)` or compile-time constants/placeholders. |
| Runtime `Assembly` / `Type` variable or open generic in `AddValidatorsFrom*` | `AOTV002` (Warning) | Use `AddValidatorsFromAssemblyContaining<ConcreteValidator>()`, `typeof(T).Assembly`, or `Assembly.GetExecutingAssembly()`. |
| Custom runtime `IPropertyValidator` / `Expression.Compile()` pipelines | Not supported (compile error / `AOTV001`) | Compose built-in rules, stateless `Must`, or `Custom(Action<TProperty, ValidationContext<T>>)`. |
| Unregistered custom POCO in `CustomState` / `AttemptedValue` JSON | Falls back to `ToString()` on write; `JsonElement` on read | Store primitives/dictionaries/`JsonNode`, or attach a source-generated `JsonSerializerContext` to `JsonSerializerOptions`. |
| Referencing `AotValidation.Bridge` alongside `FluentValidation` | Compile-time type ambiguity | Remove the official `FluentValidation` package, or migrate directly to the `AotValidation` namespace. |

---

## 3. Not Yet Implemented (Planned Roadmap — `v0.3.0` to `v1.0.0`)

The following FluentValidation `12.2.0` features are **not** permanent incompatibilities — they are scheduled for upcoming milestones. Track live progress in the [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md) (currently **61.1% — `44 / 72` items verified**).

| Milestone | Planned Features |
| --- | --- |
| **`v0.3.0`** | Conditional rules (`When`, `Unless`, shared conditions), nested/child validators (`SetValidator`, `ChildRules`), collection rules (`RuleForEach`), polymorphic inheritance (`SetInheritanceValidator`), `RuleSet` & validator selectors, model-level rules, `InlineValidator`, and `PreValidate`. |
| **`v0.4.0`** | Async validation (`ValidateAsync`, `MustAsync`), localization (`LanguageManager`, localized messages/names), `IValidatorDescriptor`, `TestHelper` (`TestValidate` / assertion helpers), `PropertyChain`, and AOT-safe `AssemblyScanner` replacement. |
| **`v1.0.0`** | Full `AOTVxxx` diagnostic catalog & Roslyn code fixes, BenchmarkDotNet comparison suite, final edge-case audit, and `PublicAPI.Shipped.txt` freeze. |

## See Also

- [Getting Started & Configuration](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/getting-started.md)
- [Migrating from FluentValidation](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/migration-from-fluentvalidation.md)
- [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md)
