---
id: T-016
title: Developer guide and demo walkthrough
status: draft
tier: stretch
depends_on: [T-014]
spec: ["Brief: written notes", "docs/SPEC.md §10", ".claude/rules/docs.md"]
estimate: 10m
---
## Goal
A new developer can find where to start, run and test the project, and see what the API returns for every scenario in `requests.http`, with real captured responses.

## In scope
- `docs/DEVELOPER_GUIDE.md`:
  - where to start: the code reading order (`Program.cs` → `WorkflowEndpoints.cs` → `WorkflowOrchestrator.RunWorkflowAsync` → `EvidenceService` → `RiskEvaluator` → `ApprovalGate` → `ActionExecutor` → `IAuditLog`);
  - prerequisites and the run, test and request commands;
  - repository map and what lives in `Core` versus `Api`;
  - how to add an action (points to the `add-workflow-action` skill);
  - troubleshooting (state resets on restart, 401 for missing headers, 400 for unexpected body members, which port to use);
  - a table from each CLAUDE.md security invariant (1-11) to the tests that prove it;
  - a short primer on the ticket, hook and review workflow with a link to `docs/ENGINEERING_GUIDE.md`.
- `docs/DEMO.md`: all 15 scenarios from `requests.http` (1-10, 11a, 11b, 12-15), each with the request, what to expect, and the response the owner captured. Includes the order to run them (restart the API first, because scenario 3 changes `vendor-x` and state is in memory).
- One link line in `README.md` to each file.

## Out of scope
- Code changes, new packages, OpenAPI or Postman files, the CLI (T-010).
- Inventing or "expecting" a response and presenting it as captured.

## Acceptance criteria
- [ ] AC1 — following only `DEVELOPER_GUIDE.md`, a developer can build, test, run the API and send a request (owner checks on a fresh clone).
- [ ] AC2 — every scenario in `DEMO.md` has a response captured by the owner, labelled as captured; none is written by Claude.
- [ ] AC3 — scenario numbers and requests in `DEMO.md` match `requests.http`.
- [ ] AC4 — every test name cited in the invariant table exists in `tests/` (grep output in the log).
- [ ] AC5 — `README.md` links both files; neither file has a TODO; each is under about 150 lines (long responses may be abridged and labelled).

## Tests
- Owner runs the guide's commands on a fresh clone → AC1
- Owner pastes the responses; reading against `requests.http` → AC2, AC3
- Command output (grep for the test names) pasted in the log → AC4
- `wc -l` and `grep -n TODO` on both files → AC5

## Log
- 2026-12-09 22:39 · claude · drafted from the owner's request after T-014; stretch because the brief's required notes are done (T-012)
- 2026-12-09 22:34 · claude · ticket created (draft)
- 2026-12-09 22:43 · owner · committed 356d285 "docs: record submission-readiness checks and draft the developer guide ticket"
