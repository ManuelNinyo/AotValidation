# Contributing to AotValidation

Thank you for your interest in contributing to **AotValidation**!

## Workflow: GitHub Flow + Release Please

- **`main`** is the single protected, always-deployable branch. Direct pushes and force-pushes are blocked.
- Create short-lived branches from `main` using clear prefixes:
  - `feature/<topic>`
  - `fix/<topic>`
  - `docs/<topic>`
  - `chore/<topic>`
- Integrate all changes via **Pull Requests** targeting `main`. CI status checks must pass before merging.

## Local Setup

Run the bootstrap script for your platform to enable versioned Git hooks (`.githooks/`):

- **Linux / macOS:** `./setup.sh`
- **Windows PowerShell:** `./setup.ps1`

This activates:
- `commit-msg`: Enforces [Conventional Commits](https://www.conventionalcommits.org/) (`feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`, optional `(scope)`, optional `!` for breaking changes).
- `pre-commit`: Runs `dotnet format --verify-no-changes` exclusively on staged `.cs` files (excluding `reference/`).

## Public API Changes

Both `AotValidation` and `AotValidation.FluentValidation` enable `Microsoft.CodeAnalysis.PublicApiAnalyzers`. Update `PublicAPI.Unshipped.txt` whenever adding or modifying public APIs. Do not alter `PublicAPI.Shipped.txt` outside a release freeze.

## Releases & NuGet Publishing

Merging Conventional Commits into `main` triggers **Release Please** (`.github/workflows/release.yml`), which maintains semantic versioning, updates `CHANGELOG.md`, and opens a release PR. Once merged, Release Please creates a `v*` tag and publishes `.nupkg`/`.snupkg` artifacts to NuGet.org via **OIDC Trusted Publishing** inside the protected `nuget-release` GitHub environment.
