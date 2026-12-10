---
id: T-010
title: CLI adapter - demo and run
status: done
tier: stretch
depends_on: [T-008]
spec: [".claude/rules/cli.md", "Architecture guide: demo scenarios", "CLAUDE.md Commands"]
estimate: 10m
---
## Goal
Stretch 1. A cross-platform demo that runs the whole story in one process, calling Core directly.

## In scope
- `src/RegulatedWorkflow.Cli` (console), added to the solution, referencing Core.
- `demo`: every built scenario in order, one summary line + JSON response each, then the tenant-a audit events.
- `run` with flags `--tenant --user --role --vendor [--action] [--approved-by] [--question] [--idempotency-key]`.
- Hand-parsed arguments; usage text and exit code 2 on bad input; same JSON options as the API.
- README "Scope and time" and run commands updated.

## Out of scope
- Calling the API over HTTP. Any argument-parsing package.

## Acceptance criteria
- [x] AC1 — `dotnet run --project src/RegulatedWorkflow.Cli -- demo` exits 0 and prints the expected outcome for every built scenario.
- [x] AC2 — `run` with the scenario 1 flags prints the same JSON shape as the API.
- [x] AC3 — unknown command or missing `--tenant` → usage text, exit code 2.
- [x] AC4 — `--help` states that `--role` is a demo convenience, not an auth model.
- [x] AC5 — README lists the CLI under what was built after the core, with its run command.

## Tests
- Command output of AC1–AC4, key lines pasted in the log.
- Optional: `CliTests.ParseArgs_*` for the parser.

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 23:13 · owner · status draft → approved (detected)
- 2026-12-09 23:15 · claude · status approved → in_progress
- 2026-12-09 23:17 · claude · plan approved by owner (option A): new src/RegulatedWorkflow.Cli (csproj with FrameworkReference Microsoft.AspNetCore.App for DI and logging, no NuGet packages; Program, CliArguments, DemoRunner), slnx and tests csproj references, tests/CliTests.cs, README and DEVELOPER_GUIDE text; AC1 → Demo_AllScenariosMatchExpected, AC2 → Run_Scenario1_HasApiShape, AC3 → ParseArgs_* tests, AC4 → Help_SaysRoleIsNotAuth, AC5 → README; risks: scenarios 13–15 are API-adapter checks and are not in demo; audit chain not built (T-015) so only audit events print
- 2026-12-09 23:17 · hook · blocked claude (guard-bash): Do not write files through the shell (>, >>, tee, sed -i). Use the Edit or Write tool so the ticket and write guards apply.
- 2026-12-09 23:23 · hook · blocked claude (guard-bash): Do not write files through the shell (>, >>, tee, sed -i). Use the Edit or Write tool so the ticket and write guards apply.
- 2026-12-09 23:23 · claude · decisions: Program uses a named entry class (CliEntry), not top-level statements, because the generated Program type clashed with the API's Program in the test project; shell writes were blocked by guard-bash (I was trying to create the CLI files with heredocs), so I used the Write tool; --role accepts names only (a numeric value is rejected); the default --question is a fixed non-sensitive string; demo prints audit events as sequence, type, run id and outcome only
- 2026-12-09 23:23 · claude · ready for review: AC1 ✓ Demo_AllScenariosMatchExpected + `demo` printed 13 "[ok]" lines, "All scenarios matched.", exit 0 · AC2 ✓ Run_Scenario1_HasApiShape (high, blocked_pending_approval, requiresApproval true, corr-a-vx-001 flagged and not cited) · AC3 ✓ ParseArgs_BadInput_ReturnsError (9 cases) + `bogus` and missing `--tenant` both printed usage, exit 2 · AC4 ✓ Help_SaysRoleIsNotAuth + `--help` output shows the note, exit 0 · AC5 ✓ README Commands and Scope sections · 212 tests passing, 0 warnings · open: demo excludes scenarios 13–15 (API-adapter checks); the audit chain line from the rules file is absent until T-015
- 2026-12-09 23:23 · claude · status in_progress → in_review; activity since in_progress: 18 edits across 10 files, 16 shell commands, 2 blocked attempts
- 2026-12-09 23:24 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-010-review-1.md)
- 2026-12-09 23:25 · owner · status in_review → done (detected)
- 2026-12-09 23:26 · owner · committed 9362a60 "feat(cli): add console adapter with demo and run commands"
