# FluentValidation Parity Tracker

**Pinned Reference:** `FluentValidation/FluentValidation` tag **`12.2.0`** (commit SHA `299ef377bde844af7d28b7aa21786a6853f930e3`)
**Reference Location:** `reference/FluentValidation.Tests/` (excluded from solution, formatting, analyzers, and CodeQL)
**Permanent Limitations:** See [Incompatibilities & Limitations](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/incompatibilities.md) for patterns incompatible by design under Native AOT and compile-time interception.

## Legend
- `[ ]` Not started
- `[~]` Bootstrapped / Partial (initial end-to-end slice implemented)
- `[x]` Full parity verified

## Summary by Milestone

| Milestone | Theme | Issues | Status |
| --- | --- | --- | --- |
| `v0.1.0` | Foundation, Core Engine & Sync Interceptors | 6 | Completed |
| `v0.2.0` | Advanced Rules, Strings, Formatting & Compatibility Bridge | 6 | Completed |
| `v0.3.0` | Composition, Conditionals, Collections & Polymorphism | 6 | Planned |
| `v0.4.0` | Async Validation, Localization & Ecosystem | 6 | Planned |
| `v1.0.0` | Complete Parity, Diagnostics, Benchmarks & API Freeze | 5 | Planned |

---

## v0.1.0 — Foundation, Core Engine & Sync Interceptors

### 1. Core validation contracts and ValidationResult semantics
- [x] `ValidationResultTests.cs` (`IsValid`, `Errors`, `RuleSetsExecuted`, `ToString()`, `ToDictionary()`, combining constructor, cached `ValidationResult.Valid` singleton for 0 B happy path, AOT-safe JSON serialization)
- [x] `AbstractValidatorTester.cs` (core M1 contracts: `AbstractValidator<T>`, `IValidator<T>`, `IValidator.CanValidateInstancesOfType`, `RuleFor`, `Severity`)
- [x] `ValidateAndThrowTester.cs` (`ValidateAndThrow` semantics and full `ValidationException` constructors & formatting)

### 2. Nullability and emptiness rules
- [x] `NotNullTester.cs` (`NotNull` across reference types, nullable & non-nullable value types, PascalCase formatting, 0 B happy path)
- [x] `NullTester.cs` (`Null` across reference types, nullable & non-nullable value types, 0 B happy path)
- [x] `NotEmptyTester.cs` (`NotEmpty` across strings, value types, nullable value types, arrays, collections, `IEnumerable`, 0 B happy path)
- [x] `EmptyTester.cs` (`Empty` across strings, value types, nullable value types, arrays, collections, `IEnumerable`, 0 B happy path)

### 3. Length and range rules
- [x] `LengthValidatorTests.cs` (`Length(min, max)`, lambda `Length(min, max)`, `MinimumLength`, `MaximumLength`, 0 B happy path)
- [x] `ExactLengthValidatorTester.cs` (`Length(exact)`, `ExactLength`, lambda overloads, `ExactLengthValidator` error code, 0 B happy path)
- [x] `InclusiveBetweenValidatorTests.cs` (`InclusiveBetween` primitives, `IComparable<T>`, strings, nullables, custom `IComparer<T>`, 0 B happy path)
- [x] `ExclusiveBetweenValidatorTests.cs` (`ExclusiveBetween` primitives, `IComparable<T>`, strings, nullables, custom `IComparer<T>`, 0 B happy path)

### 4. Equality and comparison rules
- [x] `EqualValidatorTests.cs`
- [x] `NotEqualValidatorTests.cs`
- [x] `GreaterThanValidatorTester.cs`
- [x] `GreaterThanOrEqualToValidatorTester.cs`
- [x] `LessThanValidatorTester.cs`
- [x] `LessThanOrEqualToValidatorTester.cs`

### 5. Incremental generator, C# Interceptors, and core diagnostics (`AOTV001`)
- [x] Static discovery of `AbstractValidator<T>` subclasses and `RuleFor` calls
- [x] `GetInterceptableLocation` / `[InterceptsLocation(int version, string data)]` emission
- [x] `AOTV001` diagnostic for non-interceptable / unsupported rule expressions
- [x] Zero-reflection happy path verified via `GC.GetAllocatedBytesForCurrentThread()`

### 6. Dependency injection registration without reflection
- [x] `DependencyInjectionExtensions/ServiceCollectionExtensionsTests.cs`

---

## v0.2.0 — Advanced Rules, Strings, Formatting & Compatibility Bridge

### 7. String, regex, and format validators
- [x] `EmailValidatorTests.cs` (`EmailAddress` with `EmailValidationMode.AspNetCoreCompatible` span checks and `EmailValidationMode.Net4xRegex` `[GeneratedRegex]`, 0 B happy path)
- [x] `CreditCardValidatorTests.cs` (`CreditCard` via `SearchValues<char>` and span-based Luhn validation, 0 B happy path)
- [x] `RegularExpressionValidatorTests.cs` (`Matches` across all 6 overloads, hoisted static `Regex` for constant patterns, `[GeneratedRegex]` static methods, `RegularExpression` placeholder, 0 B happy path)

### 8. Numeric precision and enum validators
- [x] `PrecisionScaleValidatorTests.cs` (`PrecisionScale(precision, scale, ignoreTrailingZeros)` for `decimal`/`decimal?` via `decimal.GetBits` + `UInt128`, 0 B happy path)
- [x] `EnumValidatorTests.cs` (`IsInEnum` with compile-time switch tables and zero-reflection `[Flags]` bitmask helpers, 0 B happy path)
- [x] `StringEnumValidatorTests.cs` (`IsEnumName(enumType, caseSensitive)` with compile-time case-sensitive/insensitive lookups, no `Enum.IsDefined`, 0 B happy path)

### 9. Custom predicates and Custom() rules
- [x] `PredicateValidatorTester.cs` (`Must` 1/2/3-parameter overloads, static lambda inlining, zero closures, `AOTV003` diagnostic for captured runtime state, 0 B happy path)
- [x] `CustomValidatorTester.cs` (`Custom` with `IValidationContext` / `ValidationContext<T>` and thread-local context pooling, 0 B happy path)

### 10. Messages, formatter, severity, state, and hooks
- [x] `CustomMessageFormatTester.cs` (`WithMessage`, `WithErrorCode`, `WithName`, `OverridePropertyName`, lazy failure-only formatting, 0 B happy path)
- [x] `MessageFormatterTests.cs` (`AotValidation.Internal.MessageFormatter` span-based placeholder & format-specifier formatting)
- [x] `UserSeverityTester.cs` (`WithSeverity` constant and lambda overloads, `ValidatorOptions.Global.Severity`)
- [x] `UserStateTester.cs` (`WithState` lambda overloads)
- [x] `OnFailureHookTester.cs` (`OnFailure` 1/2/3-parameter overloads and `ValidatorOptions.Global.OnFailureCreated`)

### 11. Rule builder chaining, cascading, and dependencies
- [x] `RuleBuilderTests.cs`
- [x] `ChainingValidatorsTester.cs`
- [x] `ChainedValidationTester.cs`
- [x] `CascadingFailuresTester.cs` (`CascadeMode.Continue` / `CascadeMode.Stop`, `ClassLevelCascadeMode`, `RuleLevelCascadeMode`, `.Cascade(...)`, `ValidatorOptions.Global.Default*CascadeMode`, lowered to early branches)
- [x] `RuleDependencyTests.cs` (`.DependentRules(...)`)
- [x] `DefaultValidatorExtensionTester.cs`
- [x] `ExtensionTester.cs`

### 12. Drop-in bridge package and JSON serialization
- [x] `JsonSerializationTests.cs` (AOT-safe `AotValidationJsonSerializerContext`, `ValidationResultJsonConverter`, `ValidationFailureJsonConverter`, and `FluentValidationJsonSerializerContext` with zero reflection)
- [x] `AotValidation.FluentValidation` drop-in compatibility bridge (`AotValidation.Bridge` NuGet package with full M1 + M2 parity)

---

## v0.3.0 — Composition, Conditionals, Collections & Polymorphism

### 13. Conditional validation (`When`, `Unless`, shared conditions)
- [ ] `ConditionTests.cs`
- [ ] `SharedConditionTests.cs`

### 14. Nested validators and child rules
- [ ] `ChildRulesTests.cs`
- [ ] `ComplexValidationTester.cs`

### 15. Collection validation (`RuleForEach`)
- [ ] `ForEachRuleTests.cs`
- [ ] `CollectionValidatorWithParentTests.cs`

### 16. Inheritance and polymorphic validators (`SetInheritanceValidator`)
- [ ] `InheritanceValidatorTest.cs`

### 17. RuleSets and validator selectors
- [ ] `RulesetTests.cs`
- [ ] `ValidatorSelectorTests.cs`

### 18. Model-level, InlineValidator, and PreValidate hooks
- [ ] `ModelLevelValidatorTests.cs`
- [ ] `InlineValidatorTester.cs`
- [ ] `TestValidatorWithPreValidate.cs`

---

## v0.4.0 — Async Validation, Localization & Ecosystem

### 19. Async validation parity (`ValidateAsync`, `MustAsync`)
- [ ] `SyncAsyncParityTests.cs`

### 20. Localization and LanguageManager
- [ ] `LanguageManagerTests.cs`
- [ ] `LocalisedMessagesTester.cs`
- [ ] `LocalisedNameTester.cs`

### 21. Validator descriptor metadata
- [ ] `ValidatorDescriptorTester.cs`

### 22. TestHelper and validator testing assertions
- [ ] `ValidatorTesterTester.cs`

### 23. Name resolution, PropertyChain, TrackingCollection, and AccessorCache
- [ ] `NameResolutionPluggabilityTester.cs`
- [ ] `PropertyChainTests.cs`
- [ ] `TrackingCollectionTests.cs`
- [ ] `AccessorCacheTests.cs`

### 24. AOT-safe AssemblyScanner replacement
- [ ] `AssemblyScannerTester.cs`

---

## v1.0.0 — Complete Parity, Diagnostics, Benchmarks & API Freeze

### 25. Final edge-case audit across all reference suites
- [ ] Verify 100% of test fixtures and helpers (`Person.cs`, `CultureScope.cs`, `StreetNumberComparer.cs`, `TestExtensions.cs`, `TestMessages.Designer.cs`, `TestValidator.cs`) are covered by parity tests.

### 26. Full `AOTVxxx` diagnostic catalog and Roslyn code fixes
- [ ] Complete diagnostics for dynamic RuleSets, reflection-based selectors, runtime expression trees, and un-interceptable DI calls.

### 27. Official BenchmarkDotNet suite & published comparison
- [ ] Expand benchmarks across happy path, failures, collections, nested validators, and async rules against FluentValidation `12.2.0`.

### 28. Migration guide and full API documentation
- [ ] Publish drop-in migration guide for existing FluentValidation users targeting Native AOT.

### 29. Public API freeze (`PublicAPI.Shipped.txt`) and `v1.0.0` release
- [ ] Freeze `PublicAPI.Shipped.txt` for `AotValidation` and `AotValidation.FluentValidation`.

---

## Reference Helper / Fixture Files (Non-Suite)
These files in `reference/FluentValidation.Tests/` support the test suites above:
- `CultureScope.cs`
- `Person.cs`
- `StreetNumberComparer.cs`
- `TestExtensions.cs`
- `TestMessages.Designer.cs`
- `TestValidator.cs`
- `LICENSE.txt`
