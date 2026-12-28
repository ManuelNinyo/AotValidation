# Security & Code Quality Strategy

AotValidation enforces strict compile-time quality, static analysis, API governance, and SAST checks without excessive rule overlap.

## Active Analyzers & Static Checks

| Tool | Scope | Purpose | Why Chosen |
| --- | --- | --- | --- |
| **.NET SDK Analyzers** (`AnalysisLevel=latest-all`) | All projects | Correctness, performance, trimming, globalization, and security rules (`CA*`, `IL*`) | Zero extra dependency; authoritative rules for .NET 8/9/10 and Native AOT (`IL2xxx`/`IL3xxx`). |
| **`SonarAnalyzer.CSharp`** | All projects | Bug detection, code smells, control-flow and maintainability checks (`S*`) | Industry-standard deep flow analysis complementing SDK analyzers. |
| **`Meziantou.Analyzer`** | All projects | Performance, allocation, culture-safety, and async hygiene (`MA*`) | Lightweight and high signal-to-noise for modern high-performance libraries without duplicating Sonar's flow engine. |
| **`Microsoft.CodeAnalysis.Analyzers`** | `AotValidation.Generator` | Roslyn analyzer/generator contract compliance (`RS10xx`, `RS20xx`) | Mandatory for safe `IIncrementalGenerator` implementation and caching. |
| **`Microsoft.CodeAnalysis.PublicApiAnalyzers`** | `AotValidation`, `AotValidation.FluentValidation` | Tracks shipped vs unshipped public API surface | Prevents accidental breaking changes to FluentValidation-compatible contracts. |

## CI Security & SAST

| Tool | Workflow | Coverage |
| --- | --- | --- |
| **GitHub CodeQL (`csharp`, `security-extended`)** | `security.yml` | Deep semantic taint/dataflow SAST across library and generator code (`reference/**` explicitly excluded). |
| **GitHub Dependency Review Action** | `security.yml` | Blocks PRs that introduce vulnerable or license-incompatible transitive dependencies. |
| **`dotnet list package --vulnerable --include-transitive`** | `ci.yml` | NuGet advisory database audit on every push and PR. |

## Architectural & Packaging Guardrails

- **NetArchTest.Rules** (`AotValidation.Architecture.Tests`) guarantees runtime and bridge assemblies never depend on `System.Reflection.Emit` or `Microsoft.CodeAnalysis`.
- **Compile-time AOT diagnostics (`AOTV001`–`AOTV003`)** catch non-interceptable call sites, dynamic DI assembly scans, and state-capturing `Must`/`Custom` predicates at build time.
- **Reflection-free JSON serialization** (`AotValidationJsonSerializerContext` and `FluentValidationJsonSerializerContext`) guarantees `ValidationResult` and `ValidationFailure` serialize cleanly under `<PublishAot>true</PublishAot>` with zero `IL2xxx`/`IL3xxx` warnings.
- **Automated `.nupkg` inspection** verifies `analyzers/dotnet/cs/AotValidation.Generator.dll`, `buildTransitive/AotValidation.props`, all target frameworks (`net8.0`, `net9.0`, `net10.0`), and zero `Microsoft.CodeAnalysis.*` dependencies in the `.nuspec`.
- **Native AOT smoke test** publishes with `<PublishAot>true</PublishAot>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` and executes the resulting binary.
