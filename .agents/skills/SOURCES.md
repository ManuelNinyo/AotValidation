# External Skill Sources

This directory (`.agents/skills/`) is the single canonical source of truth for AI agent skills in **AotValidation**.

The following official .NET skills were selectively imported from [`dotnet/skills`](https://github.com/dotnet/skills) at commit SHA `33c0c744b09ba5c8c0f73b0ec12cbedbc8806412` under the **MIT License** (Copyright (c) .NET Foundation and Contributors):

| Skill | Upstream Path | License | Purpose |
| --- | --- | --- | --- |
| `dotnet-aot-compat` | `plugins/dotnet-upgrade/skills/dotnet-aot-compat` | MIT | Native AOT and trimming compatibility guidance |
| `csharp-expert` | `plugins/dotnet/skills/csharp-expert` | MIT | Modern C# language idioms and best practices |
| `analyzing-dotnet-performance` | `plugins/dotnet-diag/skills/analyzing-dotnet-performance` | MIT | .NET performance and memory analysis |
| `microbenchmarking` | `plugins/dotnet-diag/skills/microbenchmarking` | MIT | BenchmarkDotNet authoring and diagnostics |
| `nuget-trusted-publishing` | `plugins/dotnet-advanced/skills/nuget-trusted-publishing` | MIT | NuGet.org OIDC Trusted Publishing setup |
| `convert-to-cpm` | `plugins/dotnet-nuget/skills/convert-to-cpm` | MIT | Central Package Management (`Directory.Packages.props`) |
| `directory-build-organization` | `plugins/dotnet-msbuild/skills/directory-build-organization` | MIT | MSBuild `Directory.Build.props` hygiene |
| `test-authoring` | `plugins/dotnet-test/skills/test-authoring` | MIT | Automated test authoring standards |

Irrelevant skills (MAUI, Blazor, WinForms, EF Core, Aspire, template engine, test framework migrations, etc.) were intentionally excluded to keep agent context lean.

## Project-Authored Skills (Apache 2.0)

| Skill | Purpose |
| --- | --- |
| `incremental-generator-and-interceptors` | Incremental Roslyn generator caching, C# Interceptors, diagnostics, and zero-allocation hot-path rules |
| `fluentvalidation-parity-porting` | Porting tests from `reference/FluentValidation.Tests/` and updating `docs/parity-tracker.md` |
| `github-flow-and-releases` | GitHub Flow, Conventional Commits, `PublicAPI.Unshipped.txt`, and Release Please workflow |
