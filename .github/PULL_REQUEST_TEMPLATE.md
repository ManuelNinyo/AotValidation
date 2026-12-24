## Summary
<!-- Briefly describe what this PR changes and why. -->

## Related Issues
<!-- e.g. Closes #12 -->

## Checklist
- [ ] PR title follows Conventional Commits (`feat`, `fix`, `docs`, `chore`, etc.)
- [ ] `dotnet format --verify-no-changes` passes
- [ ] `dotnet build -c Release` passes with zero warnings
- [ ] `dotnet test -c Release` passes (unit, allocation, generator, incrementality, architecture, `.nupkg`)
- [ ] `PublicAPI.Unshipped.txt` updated if public API changed
- [ ] `docs/parity-tracker.md` updated if porting FluentValidation parity tests
