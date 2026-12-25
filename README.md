# AotValidation

[![CI](https://github.com/ManuelNinyo/AotValidation/actions/workflows/ci.yml/badge.svg)](https://github.com/ManuelNinyo/AotValidation/actions/workflows/ci.yml)
[![Security](https://github.com/ManuelNinyo/AotValidation/actions/workflows/security.yml/badge.svg)](https://github.com/ManuelNinyo/AotValidation/actions/workflows/security.yml)
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](https://github.com/ManuelNinyo/AotValidation/blob/main/LICENSE)

**AotValidation** is an open-source .NET validation library targeting **100% API compatibility with [FluentValidation](https://github.com/FluentValidation/FluentValidation)** (pinned reference: `12.2.0`), powered by **Roslyn Incremental Source Generators** and **C# Interceptors**.

- **Zero changes** to existing validators (plus `AotValidation.FluentValidation` drop-in bridge)
- **Zero reflection** on validation execution
- **0 bytes allocated** on the happy path (shared valid `ValidationResult`)
- **Full Native AOT & trimming compatibility** (`net8.0`, `net9.0`, `net10.0`)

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
- **`src/AotValidation.Generator`**: Strict `netstandard2.0` `IIncrementalGenerator` with value-equatable models, modern `GetInterceptableLocation` interception, and `AOTV001` diagnostics for non-interceptable expressions.
- **`src/AotValidation.FluentValidation`**: Optional drop-in compatibility bridge for projects migrating from `FluentValidation` namespaces to Native AOT. Do **not** reference it alongside the official `FluentValidation` package.

> **Disclaimer:** AotValidation is an independent open-source project and is not affiliated with, sponsored by, or endorsed by FluentValidation.

## Quick Start

```csharp
using AotValidation;

public sealed class Customer
{
    public string? Name { get; set; }
    public string? Code { get; set; }
}

public sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(c => c.Name).NotNull().NotEmpty().MinimumLength(2).MaximumLength(50);
        RuleFor(c => c.Code).NotEmpty();
    }
}

var validator = new CustomerValidator();
var result = validator.Validate(new Customer { Name = "Ada", Code = "C001" });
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
| [FluentValidation Parity Tracker](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/parity-tracker.md) | Feature-by-feature parity status against FluentValidation `12.2.0` |
| [Security & Code Quality Strategy](https://github.com/ManuelNinyo/AotValidation/blob/main/docs/security-and-quality.md) | Analyzers, trimming/AOT checks, and supply-chain security |
| [Contributing Guide](https://github.com/ManuelNinyo/AotValidation/blob/main/CONTRIBUTING.md) | Branching workflow, Conventional Commits, and PR checklist |
| [Changelog](https://github.com/ManuelNinyo/AotValidation/blob/main/CHANGELOG.md) | Release history and changes |
| [Agent Skills Sources](https://github.com/ManuelNinyo/AotValidation/blob/main/.agents/skills/SOURCES.md) | Inventory and licenses of repository AI agent skills |
| [Source & Issues](https://github.com/ManuelNinyo/AotValidation/issues) | Bug reports, feature requests, and milestone roadmap |

## License

Licensed under the [Apache License, Version 2.0](https://github.com/ManuelNinyo/AotValidation/blob/main/LICENSE). See [NOTICE](https://github.com/ManuelNinyo/AotValidation/blob/main/NOTICE) for third-party attributions.
