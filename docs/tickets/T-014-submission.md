---
id: T-014
title: Submission readiness
status: draft
tier: core
depends_on: [T-012]
spec: ["Brief: GitHub repository, private until the interview day"]
estimate: 5m
---
## Goal
The repository is clean, reproducible and ready to make public on interview day.

## In scope
- Claude verifies (read-only commands) and reports; the owner fixes anything git-related and flips visibility.
- Re-run whenever a stretch ticket is completed after the core.

## Out of scope
- Any git write by Claude. Changing code (open a ticket instead).

## Acceptance criteria
- [ ] AC1 — `git ls-files` shows no `prep/`, `.claude/logs/`, `.claude/settings.local.json`, `bin/` or `obj/`.
- [ ] AC2 — `git log -p | grep -iE "password|secret|apikey|BEGIN (RSA|EC|OPENSSH) PRIVATE"` finds nothing real.
- [ ] AC3 — every ticket in the README backlog is `done` or explicitly listed in README "Scope and time" as not built.
- [ ] AC4 — owner: fresh clone → `dotnet test` and the README run commands work; "Time spent" filled in.
- [ ] AC5 — owner: tags `core-complete` (and `timebox-1h` at the 1-hour mark, if taken); on interview day makes the repo public and opens it logged out to check.

## Tests
- Command output for AC1–AC3, pasted (key lines) in the log
- Owner confirmation for AC4–AC5, logged by the owner

## Log
- 2026-12-08 07:30 · claude · drafted from the brief's submission requirements
