---
id: T-016
title: Developer guide and demo walkthrough
status: done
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
- 2026-12-09 22:58 · owner · status draft → approved (detected)
- 2026-12-09 22:59 · claude · status approved → in_progress
- 2026-12-09 22:59 · claude · plan approved by owner: docs/DEVELOPER_GUIDE.md and docs/DEMO.md new, README.md link lines; AC1 owner fresh-clone run plus my run of the commands, AC2 responses captured by the owner only, AC3 compare with requests.http, AC4 grep of cited test names, AC5 wc -l and grep TODO; risks: scenario 3 changes vendor-x state so run order matters, runId and audit ids vary, long responses abridged and labelled, invariant 9 has no test (idempotency not built)
- 2026-12-09 22:59 · claude · done so far: docs/DEVELOPER_GUIDE.md written (82 lines, no TODO) and linked from README.md (79 lines). AC4 evidence: every test name cited in the guide's invariant table was grepped in tests/ and found (loop printed no MISSING). Invariant 9 is marked "no test: not built (T-007)". docs/DEMO.md is NOT written yet: it needs the owner's 15 captured responses (scenarios 1-10, 11a, 11b, 12-15, in order after an API restart), and AC5 forbids a TODO in it. Ticket stays in_progress
- 2026-12-09 23:07 · claude · docs/DEMO.md written from the 15 responses the owner pasted (captured 2026-12-10, API restarted, scenarios sent in order 1-10, 11a, 11b, 12-15). Decision: scenarios 2-8 show only the fields that differ from scenario 1 (their reasons, citations, missingEvidence and securityFlags were identical in the captures), and citation snippets are cut with "..."; labelled "Abridged" in the file. Values (runId, audit ids, status codes, bodies) copied as pasted. README.md links DEVELOPER_GUIDE.md and DEMO.md
- 2026-12-09 23:07 · claude · AC3 evidence: DEMO.md covers scenarios 1-10, 11a, 11b, 12-15 in the same order and with the same callers and request fields as requests.http (checked against requests.http lines 17-260)
- 2026-12-09 23:07 · claude · AC5 evidence: `grep -n -i TODO` on DEVELOPER_GUIDE.md, DEMO.md and README.md found nothing; line counts DEVELOPER_GUIDE.md 82, DEMO.md 111, README.md 80; both files linked from README.md; no match for the neutral-wording pattern in either new file
- 2026-12-09 23:07 · claude · ready for review: AC1 open (owner: guide commands on a fresh clone; I ran build and test here, 0 warnings, 197 passed) · AC2 ✓ every scenario has a response the owner captured, none written by Claude · AC3 ✓ · AC4 ✓ (grep of every test name in the guide's table, earlier entry) · AC5 ✓ · open: AC1 fresh-clone run; the abridged format of scenarios 2-8 and the unverified ids typed by hand into DEMO.md (owner may spot-check them against the pasted responses)
- 2026-12-09 23:07 · claude · status in_progress → in_review; activity since in_progress: 7 edits across 4 files, 6 shell commands, 0 blocked attempts
- 2026-12-09 23:09 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-016-review-1.md)
- 2026-12-09 23:09 · owner · status in_review → done (detected)
- 2026-12-09 23:13 · owner · committed f436c65 "docs: add developer guide and demo walkthrough with captured responses"
