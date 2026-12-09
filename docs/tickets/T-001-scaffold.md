---
id: T-001
title: Scaffold the solution
status: done
tier: core
depends_on: []
spec: ["SPEC §1", "CLAUDE.md Stack", "CLAUDE.md Layout"]
estimate: 5m
---
## Goal
An empty, building solution with the projects, strict compiler settings and only the allowed packages.

## In scope
- `RegulatedWorkflow.slnx` (or `.sln`) with `src/RegulatedWorkflow.Core` (classlib), `src/RegulatedWorkflow.Api`
  (empty web / minimal API) and `tests/RegulatedWorkflow.Tests` (xunit).
- `Directory.Build.props`: `net10.0`, `Nullable` enable, `TreatWarningsAsErrors` true, `LangVersion` latest,
  `ImplicitUsings` enable.
- Project references: Api→Core, Tests→Core and Api.
- Test packages: `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing` (plus the
  xunit template's own packages).
- `Program` visible to `WebApplicationFactory` (`public partial class Program { }` if needed).
- One smoke test so `dotnet test` runs.

## Out of scope
- The CLI project (added by T-010, stretch). Any domain code or endpoints.
- Any other package (Swashbuckle, FluentAssertions, Moq, MediatR…).

## Acceptance criteria
- [x] AC1 — `dotnet build` succeeds with 0 warnings and 0 errors.
- [x] AC2 — `dotnet test` runs and passes (1 smoke test).
- [x] AC3 — every project targets `net10.0` with nullable and warnings-as-errors from `Directory.Build.props`.
- [x] AC4 — the only PackageReferences are the allowed ones (CLAUDE.md "Stack").
- [x] AC5 — Core has no reference to ASP.NET Core.

## Tests
- `SmokeTests.Solution_Builds` → AC2
- `dotnet build` output → AC1; `.csproj` / props contents → AC3–AC5

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-08 11:43 · owner · status approved → draft (detected)
- 2026-12-08 11:44 · owner · status draft → approved (detected)
- 2026-12-08 11:48 · claude · plan approved by owner: slnx, Directory.Build.props, Core/Api/Tests csproj, Program.cs, SmokeTests.cs; AC1 dotnet build, AC2 Solution_Builds (boots API via WebApplicationFactory), AC3–AC5 props/csproj contents; risks: first restore needs nuget.org
- 2026-12-08 11:48 · claude · deviation (owner OK'd): also add .gitignore (bin/, obj/, .claude/logs/, .DS_Store), not in ticket scope
- 2026-12-08 11:48 · claude · status approved → in_progress
- 2026-12-08 11:49 · claude · ready for review: AC1 ✓ dotnet build 0/0 · AC2 ✓ SmokeTests.Solution_Builds · AC3 ✓ Directory.Build.props, no csproj overrides · AC4 ✓ packages only in Tests csproj · AC5 ✓ Core.csproj has no references · 1 test passing · open: SDK 11.0.100 is the default (no global.json), targets stay net10.0
- 2026-12-08 11:49 · claude · status in_progress → in_review; activity since in_progress: 8 edits across 8 files, 2 shell commands, 0 blocked attempts
- 2026-12-08 11:50 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-001-review-1.md)
- 2026-12-08 11:56 · ticket-reviewer · review 2: VERDICT PASS (docs/reviews/T-001-review-2.md)
- 2026-12-08 11:59 · owner · committed d53d43c "chore(scaffold): add .NET 10 solution skeleton"
- 2026-12-08 22:16 · owner · status in_review → done (detected)
- 2026-12-08 22:17 · ticket-reviewer · review 3: VERDICT PASS (docs/reviews/T-001-review-3.md)
