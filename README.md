# AotValidation

[![CI](https://github.com/ManuelNinyo/AotValidation/actions/workflows/ci.yml/badge.svg)](https://github.com/ManuelNinyo/AotValidation/actions/workflows/ci.yml)
[![Security](https://github.com/ManuelNinyo/AotValidation/actions/workflows/security.yml/badge.svg)](https://github.com/ManuelNinyo/AotValidation/actions/workflows/security.yml)
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](https://github.com/ManuelNinyo/AotValidation/blob/main/LICENSE)
[![FluentValidation Parity](https://img.shields.io/badge/FluentValidation_12.2.0_Parity-61.1%25_(v0.2.0)-blue.svg)](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md)

**AotValidation** is an open-source .NET validation library targeting **100% API compatibility with [FluentValidation](https://github.com/FluentValidation/FluentValidation)** (pinned reference: `12.2.0`), powered by **Roslyn Incremental Source Generators** and **C# Interceptors**.

- **Zero changes** to existing validators (plus `AotValidation.Bridge` drop-in bridge)
- **Zero reflection** on validation execution
- **0 bytes allocated** on the happy path (shared valid `ValidationResult`)
- **Full Native AOT & trimming compatibility** (`net8.0`, `net9.0`, `net10.0`)

## Compatibility Status

**Current compatibility with FluentValidation `12.2.0`:** **61.1% (`44 / 72` tracked items verified)** across Milestone 1 (`v0.1.0`) and Milestone 2 (`v0.2.0`), with `28` planned across upcoming milestones.

| Milestone | Scope | Progress | Status |
| --- | --- | --- | --- |
| `v0.1.0` | Core Engine, Sync Rules, Interceptors & Reflection-Free DI | 22 / 22 items (100%) | Completed |
| `v0.2.0` | Advanced Rules, Strings, Formatting & Compatibility Bridge | 22 / 22 items (100%) | Completed |
| `v0.3.0` | Conditionals, Collections, Nested Validators & Polymorphism | 0 / 12 items | Planned |
| `v0.4.0` | Async Validation, Localization & Ecosystem | 0 / 11 items | Planned |
| `v1.0.0` | Final Audit, Full `AOTVxxx` Catalog, Benchmarks & API Freeze | 0 / 5 items | Planned |

See the full checklist in the [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md).

## Installation

```bash
dotnet add package AotValidation
```

The NuGet package automatically bundles the Roslyn source generator (`analyzers/dotnet/cs/`) and MSBuild props (`buildTransitive/AotValidation.props`) to configure `<InterceptorsNamespaces>` with no extra setup.

## Architecture

```text
+-----------------------------------+
|  User Validators & .Validate(x)   |
+-----------------+-----------------+
                  |
                  v  (Roslyn build-time analysis)
+-----------------------------------+
|  AotValidation.Generator          |
|  (netstandard2.0, incremental)    |
+-----------------+-----------------+
                  |
                  v  (emits [InterceptsLocation])
+-----------------------------------+
|  Generated C# Interceptors        |
|  (compile-time call redirection)  |
+-----------------+-----------------+
                  |
                  v  (zero reflection, 0 B valid path)
+-----------------------------------+
|  AotValidation Runtime            |
|  (net8.0 / net9.0 / net10.0 AOT)  |
+-----------------------------------+
```

- **`src/AotValidation`**: Multi-targeted runtime (`net8.0;net9.0;net10.0`), bundles the generator in `analyzers/dotnet/cs/` and `buildTransitive/AotValidation.props` for automatic `<InterceptorsNamespaces>` configuration.
- **`src/AotValidation.Generator`**: Strict `netstandard2.0` `IIncrementalGenerator` with value-equatable models, modern `GetInterceptableLocation` interception, and `AOTV001`/`AOTV002`/`AOTV003` diagnostics for non-interceptable expressions, dynamic DI scans, and capturing predicates.
- **`src/AotValidation.FluentValidation`** (NuGet: **`AotValidation.Bridge`**): Optional drop-in compatibility bridge for projects migrating from `FluentValidation` namespaces to Native AOT, including AOT-safe `System.Text.Json` serialization. Do **not** reference it alongside the official `FluentValidation` package.

> **Disclaimer:** AotValidation is an independent open-source project and is not affiliated with, sponsored by, or endorsed by FluentValidation.

## Quick Start

```csharp
using AotValidation;

public sealed class Customer
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public decimal CreditLimit { get; set; }
}

public sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.Name)
            .NotNull()
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(50);

        RuleFor(c => c.Email)
            .NotEmpty()
            .EmailAddress()
            .WithMessage("'{PropertyName}' must be a valid email address.");

        RuleFor(c => c.CreditLimit)
            .PrecisionScale(10, 2, ignoreTrailingZeros: true)
            .Must(limit => limit >= 0m)
            .WithErrorCode("INVALID_LIMIT");
    }
}

var validator = new CustomerValidator();
var result = validator.Validate(new Customer
{
    Name = "Ada",
    Email = "ada@example.com",
    CreditLimit = 1500.00m,
});
// Intercepted at compile time -> 0 reflection, 0 B allocated when valid!
```

## Development

```bash
# Enable local git hooks (Conventional Commits + staged dotnet format)
./setup.sh        # or ./setup.ps1 on Windows

dotnet build -c Release
dotnet test -c Release
```

## Documentation

| Document | Description |
| --- | --- |
| [Getting Started & Configuration](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/getting-started.md) | Installation, DI setup, Native AOT config, JSON serialization, and `AOTV001`–`AOTV003` diagnostics |
| [Migrating from FluentValidation](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/migration-from-fluentvalidation.md) | Step-by-step migration guide (direct & `AotValidation.Bridge`), supported APIs, and adjustments |
| [Incompatibilities & Limitations](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/incompatibilities.md) | Patterns permanently incompatible by design (Native AOT & interceptors) vs planned roadmap features |
| [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md) | Feature-by-feature parity status against FluentValidation `12.2.0` |
| [Security & Code Quality Strategy](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/security-and-quality.md) | Analyzers, trimming/AOT checks, and supply-chain security |
| [Contributing Guide](https://github.com/ManuelNinyo/AotValidation/blob/main/CONTRIBUTING.md) | Branching workflow, Conventional Commits, and PR checklist |
| [Changelog](https://github.com/ManuelNinyo/AotValidation/blob/main/CHANGELOG.md) | Release history and changes |
| [Agent Skills Sources](https://github.com/ManuelNinyo/AotValidation/blob/main/.agents/skills/SOURCES.md) | Inventory and licenses of repository AI agent skills |
| [Source & Issues](https://github.com/ManuelNinyo/AotValidation/issues) | Bug reports, feature requests, and milestone roadmap |

## License

Licensed under the [Apache License, Version 2.0](https://github.com/ManuelNinyo/AotValidation/blob/main/LICENSE). See [NOTICE](https://github.com/ManuelNinyo/AotValidation/blob/main/NOTICE) for third-party attributions.
