---
id: T-001
title: Scaffold the solution
status: draft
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
- [ ] AC1 — `dotnet build` succeeds with 0 warnings and 0 errors.
- [ ] AC2 — `dotnet test` runs and passes (1 smoke test).
- [ ] AC3 — every project targets `net10.0` with nullable and warnings-as-errors from `Directory.Build.props`.
- [ ] AC4 — the only PackageReferences are the allowed ones (CLAUDE.md "Stack").
- [ ] AC5 — Core has no reference to ASP.NET Core.

## Tests
- `SmokeTests.Solution_Builds` → AC2
- `dotnet build` output → AC1; `.csproj` / props contents → AC3–AC5

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
