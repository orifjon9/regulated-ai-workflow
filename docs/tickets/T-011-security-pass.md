---
id: T-011
title: Security review and gap tests
status: draft
tier: core
depends_on: [T-009]
spec: ["Brief: required tests", "SPEC §9", "CLAUDE.md invariants 1-11"]
estimate: 10m
---
## Goal
Every required test from the brief exists and passes, and an independent security review finds no HIGH issues.

## In scope
- Owner runs `/check` before starting this ticket; that report is the input to the plan.
- Fix the HIGH and MEDIUM findings the owner accepts (listed in the plan).
- Add missing tests (the test-writer agent may help).

## Out of scope
- New features. Refactoring that no finding requires. Stretch tickets.

## Acceptance criteria
- [ ] AC1 — a table in the log maps each required test in the brief (tenant isolation, approval gate, audit per attempt, prompt injection, role bonus) and each core row of SPEC §9 to a passing test.
- [ ] AC2 — a fresh `/check` after the changes has no HIGH findings.
- [ ] AC3 — `dotnet test` passes; test count recorded in the log.

## Tests
- Mapping table → AC1
- `docs/reviews/security-review-N.md` → AC2
- `dotnet test` output → AC3

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
