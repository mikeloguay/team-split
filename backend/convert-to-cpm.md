# CPM Conversion Report

## 1. Conversion overview

- **Scope:** `backend/` — the .NET solution and every project beneath it in `team-split`.
- **CLI target used for baseline and validation:** `backend/team-split.slnx` (single target), which covers:
  - `TeamSplit/TeamSplit.csproj`
  - `TeamSplit.Api/TeamSplit.Api.csproj`
  - `TeamSplit.Test/TeamSplit.Test.csproj`
- **CPM management scope:** `backend/Directory.Packages.props` governs all three projects (first common ancestor of the solution and its projects). All projects share `net10.0`, so one central file is sufficient.
- **Packages centralized:** 12 unique top-level packages (6 in `TeamSplit.Api`, 5 in `TeamSplit.Test`, 1 in `TeamSplit`).
- **Skipped:** nothing. No `packages.config`, no project outside the solution, no platform-specific target frameworks.
- **MSBuild version properties:** none existed and none were added or removed. No `$(Property)` references were used for any version.
- **Shared `.props`/`.targets` files inspected:** none exist in scope or in any ancestor directory (`Directory.Build.props`, `Directory.Build.targets`, `NuGet.config`, `global.json` are all absent). No imported file contained `PackageReference` items, so no shared file was modified.
- **Conditional references preserved:** none existed; every `PackageReference` is unconditional and target-framework independent.
- **Non-version metadata preserved:** `IncludeAssets` and `PrivateAssets` on `Microsoft.EntityFrameworkCore.Design` and `coverlet.collector` were left unchanged; only the `Version` attribute was removed from managed references.
- **Dependencies left untouched:** no version was added, removed, or upgraded. The target versions in `Directory.Packages.props` are byte-for-byte the versions previously declared in the projects.

## 2. Version conflict resolutions

No conflicts existed. Every package ID was referenced by exactly one project, and each resolved version matched its requested version before conversion. Versions were already consistent, so no alignment strategy was required and no project resolves a different version after conversion.

| Package | Versions and projects | Decision | Impact |
|---------|-----------------------|----------|--------|
| — | — | None needed | None |

## 3. Package comparison: baseline vs. result

Comparison derived from `baseline-packages.json` and `after-cpm-packages.json` (top-level and transitive, all projects and frameworks): **0 differences across 86 resolved entries (12 top-level + 74 transitive)**.

**Changes**

| Project | Framework | Package | Before | After | Reason |
|---------|-----------|---------|--------|-------|--------|
| — | — | — | — | — | No changes; conversion is fully version-neutral |

**Unchanged**

| Project | Framework | Package | Version |
|---------|-----------|---------|---------|
| TeamSplit.Api | net10.0 | Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.9 |
| TeamSplit.Api | net10.0 | Microsoft.AspNetCore.OpenApi | 10.0.9 |
| TeamSplit.Api | net10.0 | Microsoft.EntityFrameworkCore.Design | 10.0.4 |
| TeamSplit.Api | net10.0 | Microsoft.OpenApi | 2.10.0 |
| TeamSplit.Api | net10.0 | Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |
| TeamSplit.Api | net10.0 | Scalar.AspNetCore | 2.16.11 |
| TeamSplit.Test | net10.0 | coverlet.collector | 10.0.1 |
| TeamSplit.Test | net10.0 | Microsoft.NET.Test.Sdk | 18.7.0 |
| TeamSplit.Test | net10.0 | Moq | 4.20.72 |
| TeamSplit.Test | net10.0 | xunit | 2.9.3 |
| TeamSplit.Test | net10.0 | xunit.runner.visualstudio | 3.1.5 |
| TeamSplit | net10.0 | Microsoft.Extensions.Logging | 10.0.9 |

Transitive resolution is unchanged as well (Api 31, Test 38, TeamSplit 5 transitive packages; identical versions before and after). `CentralPackageTransitivePinningEnabled` was intentionally left unset so transitive behavior stays exactly as before.

## 4. Risk assessment

**Low risk.** Evidence:

- Comparison shows zero requested or resolved version changes, including transitive packages.
- `dotnet restore` and `dotnet build` of `team-split.slnx` succeeded after conversion with 0 warnings and 0 errors (same as baseline).
- No `VersionOverride`, no removed MSBuild properties, no conditional-version changes, no unexplained package differences.
- SDK 11.0.100 with `net10.0` projects; `.slnx` is fully supported, so build/restore/package-list all operated on the same target before and after.

Tests were not run as part of the conversion because resolved versions did not change and no test-host concern was identified. Recommend running `dotnet test backend` (as CI does) before merge for routine confidence.

## 5. Follow-up items

1. Run `dotnet test backend` before merge if a green test run is required in addition to the successful build.
2. No security scan (`--vulnerable --include-transitive`) was performed: none was requested, no advisory needed verification, and no version moved. Consider a periodic scoped scan as separate maintenance work.
3. No deprecated-package or version alignment work was done, per the "leave dependencies as-is" instruction. Future upgrades remain a separate task.
4. The repository has staged solution-file changes (`backend/team-split.sln` deleted, `backend/team-split.slnx` added) unrelated to this conversion; review them alongside this change if they belong in the same commit.

## 6. Artifacts and usage

All artifacts live in `backend/` next to the converted projects:

| Artifact | Purpose |
|----------|---------|
| `baseline.binlog` | MSBuild binary log of the pre-conversion clean restore + build |
| `after-cpm.binlog` | MSBuild binary log of the post-conversion clean restore + build |
| `baseline-packages.json` | Resolved packages (top-level + transitive) before conversion |
| `after-cpm-packages.json` | Resolved packages (top-level + transitive) after conversion |
| `convert-to-cpm.md` | This conversion record (suitable for PR review) |

Binlogs can be opened in MSBuild Structured Log Viewer or the MSBuild binlog viewer in VS/VS Code for manual evaluation and package-resolution inspection.

**User action before merge:** decide whether the package JSON snapshots and this report should be committed alongside `Directory.Packages.props` and the three updated `.csproj` files (`*.binlog` is already covered by `.gitignore`).
