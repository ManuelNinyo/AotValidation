---
name: fluentvalidation-parity-porting
description: Step-by-step workflow for porting tests from reference/FluentValidation.Tests/, verifying exact behavioral parity, and updating docs/parity-tracker.md.
---

# FluentValidation Parity Porting Guide

Use this skill when implementing new validation rules, features, or porting tests from `reference/FluentValidation.Tests/`.

## Workflow

1. **Locate the reference tests:**
   - Check the target category and exact test file list in `docs/parity-tracker.md`.
   - Open only the specific file(s) under `reference/FluentValidation.Tests/` that correspond to the current issue—never bulk-load the entire reference suite.
2. **Verify design constraints for Native AOT & Interceptors:**
   - Determine whether the feature can be statically lowered by `AotValidation.Generator` into zero-reflection code.
   - If a dynamic/unsupported pattern exists (e.g., runtime expression trees, dynamic RuleSets, reflection-based inheritance), document the design decision and ensure an `AOTVxxx` diagnostic is emitted where static lowering is not possible.
3. **Implement minimal, zero-reflection code:**
   - Update `AotValidation` runtime contracts/helpers (update `PublicAPI.Unshipped.txt` for any new public API).
   - Update `AotValidation.Generator` using value-equatable models.
   - Update `AotValidation.FluentValidation` bridge if the feature affects drop-in compatibility namespaces.
4. **Port tests cleanly:**
   - Add xUnit tests in `tests/AotValidation.Tests` mirroring the assertions and edge cases from the reference test file.
   - Do **not** copy third-party license-incompatible files; preserve Apache 2.0 attribution in `NOTICE`.
   - Add or update snapshot tests (`Verify.SourceGenerators`) and incrementality tests if generator output changes.
   - Add allocation assertions (`GC.GetAllocatedBytesForCurrentThread()`) for happy-path scenarios.
5. **Update parity tracking:**
   - Mark the corresponding file(s) and category status in `docs/parity-tracker.md`.
   - Run `dotnet build -c Release` and `dotnet test -c Release` before committing.
