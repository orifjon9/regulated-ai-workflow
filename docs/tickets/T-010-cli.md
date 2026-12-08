---
id: T-010
title: CLI adapter - demo and run
status: draft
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
- [ ] AC1 — `dotnet run --project src/RegulatedWorkflow.Cli -- demo` exits 0 and prints the expected outcome for every built scenario.
- [ ] AC2 — `run` with the scenario 1 flags prints the same JSON shape as the API.
- [ ] AC3 — unknown command or missing `--tenant` → usage text, exit code 2.
- [ ] AC4 — `--help` states that `--role` is a demo convenience, not an auth model.
- [ ] AC5 — README lists the CLI under what was built after the core, with its run command.

## Tests
- Command output of AC1–AC4, key lines pasted in the log.
- Optional: `CliTests.ParseArgs_*` for the parser.

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
