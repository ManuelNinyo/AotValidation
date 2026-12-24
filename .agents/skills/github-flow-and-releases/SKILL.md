---
name: github-flow-and-releases
description: Strict GitHub Flow, Conventional Commits, PublicAPI.Unshipped.txt maintenance, CI verification, and Release Please conventions for AotValidation.
---

# GitHub Flow, Conventional Commits, and Releases

Use this skill when creating branches, writing commits, changing public APIs, opening pull requests, or preparing releases.

## Branching (GitHub Flow)

- `main` is the single protected, always-deployable branch.
- Create short-lived branches from `main`:
  - `feature/<topic>`
  - `fix/<topic>`
  - `docs/<topic>`
  - `chore/<topic>`
- Never push directly to `main` or force-push protected branches. Integrate all changes via Pull Requests.

## Conventional Commits

Every commit message and PR title must follow Conventional Commits (enforced locally by `.githooks/commit-msg` and in CI):

- Allowed types: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`
- Optional scope: e.g. `feat(interceptors): ...`, `fix(generator): ...`
- Breaking changes: append `!` after type/scope (e.g. `feat!: ...`) or include a `BREAKING CHANGE:` footer.

## Public API Governance

- Both `AotValidation` and `AotValidation.FluentValidation` enable `Microsoft.CodeAnalysis.PublicApiAnalyzers`.
- Every new public type/member must be recorded in `PublicAPI.Unshipped.txt` (do not edit `PublicAPI.Shipped.txt` outside a release freeze).
- Treat analyzer warnings (`RS0016`, `RS0017`, `RS0026`, `RS0027`, etc.) as errors.

## Pre-PR Verification Checklist

1. `dotnet format --verify-no-changes`
2. `dotnet build -c Release` (zero errors, zero warnings)
3. `dotnet test -c Release` (unit, allocation, snapshots, incrementality, architecture, `.nupkg` inspection)
4. Verify `dotnet list package --vulnerable --include-transitive` reports no unaddressed vulnerabilities.
5. Verify Native AOT publish smoke test passes if runtime/generator code changed.

## Automated Releases (Release Please + NuGet Trusted Publishing)

- Merging Conventional Commits into `main` updates the Release Please PR, which manages semantic versioning, `CHANGELOG.md`, and Git tags (`v*`).
- On tag creation / release publication, `.github/workflows/release.yml` packs and publishes `.nupkg`/`.snupkg` artifacts to NuGet.org via OIDC Trusted Publishing (`id-token: write`, protected environment `nuget-release`).
