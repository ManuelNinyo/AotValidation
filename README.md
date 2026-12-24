# AotValidation

[![CI](https://github.com/ManuelNinyo/AotValidation/actions/workflows/ci.yml/badge.svg)](https://github.com/ManuelNinyo/AotValidation/actions/workflows/ci.yml)
[![Security](https://github.com/ManuelNinyo/AotValidation/actions/workflows/security.yml/badge.svg)](https://github.com/ManuelNinyo/AotValidation/actions/workflows/security.yml)
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)

**AotValidation** is an open-source .NET validation library targeting **100% API compatibility with [FluentValidation](https://github.com/FluentValidation/FluentValidation)** (pinned reference: `12.2.0`), powered by **Roslyn Incremental Source Generators** and **C# Interceptors**.

- **Zero changes** to existing validators (plus `AotValidation.Bridge` drop-in bridge)
- **Zero reflection** on validation execution
- **0 bytes allocated** on the happy path (shared valid `ValidationResult`)
- **Full Native AOT & trimming compatibility** (`net8.0`, `net9.0`, `net10.0`)

## Architecture

```mermaid
flowchart LR
  UserCode["User Validators & .Validate(x) Calls"]
  Gen["AotValidation.Generator (netstandard2.0)"]
  Interceptors["Generated C# Interceptors ([InterceptsLocation])"]
  Runtime["AotValidation (net8/9/10, AOT-safe)"]

  UserCode --> Gen
  Gen --> Interceptors
  Interceptors --> Runtime
  UserCode -. "Compile-time interception" .-> Interceptors
```

- **`src/AotValidation`**: Multi-targeted runtime (`net8.0;net9.0;net10.0`), bundles the generator in `analyzers/dotnet/cs/` and `buildTransitive/AotValidation.props` for automatic `<InterceptorsNamespaces>` configuration.
- **`src/AotValidation.Generator`**: Strict `netstandard2.0` `IIncrementalGenerator` with value-equatable models, modern `GetInterceptableLocation` interception, and `AOTV001` diagnostics for non-interceptable expressions.
- **`src/AotValidation.FluentValidation`** (NuGet: **`AotValidation.Bridge`**): Optional drop-in compatibility bridge for projects migrating from `FluentValidation` namespaces to Native AOT. Do **not** reference it alongside the official `FluentValidation` package.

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

- [FluentValidation Parity Tracker](docs/parity-tracker.md)
- [Security & Code Quality Strategy](docs/security-and-quality.md)
- [Contributing Guide](CONTRIBUTING.md)
- [Agent Skills Sources](.agents/skills/SOURCES.md)

## License

Licensed under the [Apache License, Version 2.0](LICENSE). See [NOTICE](NOTICE) for third-party attributions.
