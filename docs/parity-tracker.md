# FluentValidation Parity Tracker

**Pinned Reference:** `FluentValidation/FluentValidation` tag **`12.2.0`** (commit SHA `299ef377bde844af7d28b7aa21786a6853f930e3`)
**Reference Location:** `reference/FluentValidation.Tests/` (excluded from solution, formatting, analyzers, and CodeQL)

## Legend
- `[ ]` Not started
- `[~]` Bootstrapped / Partial (initial end-to-end slice implemented)
- `[x]` Full parity verified

## Summary by Milestone

| Milestone | Theme | Issues | Status |
| --- | --- | --- | --- |
| `v0.1.0` | Foundation, Core Engine & Sync Interceptors | 6 | In Progress (Bootstrap) |
| `v0.2.0` | Advanced Rules, Strings, Formatting & Compatibility Bridge | 6 | Planned |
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
- [~] Static discovery of `AbstractValidator<T>` subclasses and `RuleFor` calls (bootstrap)
- [~] `GetInterceptableLocation` / `[InterceptsLocation(int version, string data)]` emission (bootstrap)
- [~] `AOTV001` diagnostic for non-interceptable / unsupported rule expressions (bootstrap)
- [~] Zero-reflection happy path verified via `GC.GetAllocatedBytesForCurrentThread()`

### 6. Dependency injection registration without reflection
- [x] `DependencyInjectionExtensions/ServiceCollectionExtensionsTests.cs`

---

## v0.2.0 — Advanced Rules, Strings, Formatting & Compatibility Bridge

### 7. String, regex, and format validators
- [ ] `EmailValidatorTests.cs`
- [ ] `CreditCardValidatorTests.cs`
- [ ] `RegularExpressionValidatorTests.cs`

### 8. Numeric precision and enum validators
- [ ] `PrecisionScaleValidatorTests.cs`
- [ ] `EnumValidatorTests.cs`
- [ ] `StringEnumValidatorTests.cs`

### 9. Custom predicates and Custom() rules
- [ ] `PredicateValidatorTester.cs`
- [ ] `CustomValidatorTester.cs`

### 10. Messages, formatter, severity, state, and hooks
- [ ] `CustomMessageFormatTester.cs`
- [ ] `MessageFormatterTests.cs`
- [ ] `UserSeverityTester.cs`
- [ ] `UserStateTester.cs`
- [ ] `OnFailureHookTester.cs`

### 11. Rule builder chaining, cascading, and dependencies
- [ ] `RuleBuilderTests.cs`
- [ ] `ChainingValidatorsTester.cs`
- [ ] `ChainedValidationTester.cs`
- [ ] `CascadingFailuresTester.cs`
- [ ] `RuleDependencyTests.cs`
- [ ] `DefaultValidatorExtensionTester.cs`
- [ ] `ExtensionTester.cs`

### 12. Drop-in bridge package and JSON serialization
- [ ] `JsonSerializationTests.cs`
- [~] `AotValidation.FluentValidation` bootstrap bridge package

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
