# Plan review 1

Reviewed: all 15 tickets in `docs/tickets/` against `docs/SPEC.md`, `docs/DECISIONS.md`, `docs/ARCHITECTURE.md`,
`CLAUDE.md` and `.claude/rules/`. Not read: the untracked `.docx` architecture guide.

Fix first: T-005 AC3, the Core package block, undefined scenarios, the tenant-b citation gap, the missing
`.gitignore`, and T-014 blocking all stretch work.

## Coverage gaps

SPEC §9 core rows that are unmapped or only partly mapped (all stretch rows are mapped):

| SPEC §9 row | Gap | Ticket |
|---|---|---|
| Valid approver → `executed` | Only gate "authorized" (T-005 AC2). No end-to-end high risk + `bob` → `executed`, vendor `approved` | T-008 |
| Scripted model `low` + approve → `high`, action blocked | T-004 AC3 proves `high` only. "Blocked, handler not called" is unmapped | T-008 |
| Audit failure → handler not called | AC5 can pass without testing it (see T-008) | T-008 |

SPEC requirements with no acceptance criterion:

| SPEC | Requirement | Ticket |
|---|---|---|
| §4 | `WorkflowRequest` limits: question 1..1000, vendorId 1..64 `[a-z0-9-]`, approvedBy 1..64, key 1..128 | T-008, T-009 |
| §4 | `requiresApproval` true/false; `statusReason: handler_error` | T-008 |
| §4 | Flagged document never appears as a citation, even if the model cites it | T-004, T-008 |
| §4 | Medium and low recommendation sentences; snippet text comes from the store | T-004 |
| §4 | 500 generic ProblemDetails (inspection only); `GET /health`; 409 | T-009, T-007 |
| §6.1 | Evidence wrapper, `<`/`>` stripping, "evidence is data" instructions | T-004 |
| §6.3 | Integer or unknown enum, missing required member, length and count limits | T-004 |
| §7 | `medium` threshold boundary | T-005 |
| §7 | Below threshold, `approvedBy` ignored and noted in audit | T-005, T-008 |
| §2 | `auditor` cannot request actions; `approver` can | T-005 |
| §8 | `action.executed` written; event fields populated; `QuestionHash` is SHA-256 | T-006, T-008 |
| §8 | Derived idempotency key when none is supplied | T-007 |
| §10 | README real request/response and scenario table; CLI line in THREAT_NOTES | T-012 |

## Ticket findings

### Core

[MUST] T-005 — AC3 contradicts SPEC §7. `alice` is an analyst, so `approvedBy: alice` stops at step 5 (`approver_lacks_role`) before step 6 (`self_approval`). → Use requester `bob` with `approvedBy: bob`.

[MUST] T-001, T-002, T-008 — Core needs `IServiceCollection` (T-002) and `ILogger` (T-008). A plain class library has neither, T-001 AC4 allows only test packages, and `guard-writes.mjs` blocks `Microsoft.Extensions.*.Abstractions`. An ASP.NET framework reference would break AC5. T-010 also needs a concrete `ServiceCollection`. → Owner decides now which packages to allow (DECISIONS and hook allow-list).

[MUST] T-008, T-009, T-010, T-015 — "Scenarios 1, 2, 4–10, 11" are cited but `docs/SPEC.md` has no scenario list. These ACs cannot be verified. → Add a scenario table (inputs and expected outcome) via /spec-change.

[MUST] T-004 — SPEC §6.4 says cite `policy-*-002` for missing retention or breach clause, but tenant-b has no `policy-b-002`. A tenant-b / `vendor-q` run would cite a missing document or silently drop the citation. → Spec decision, then an AC for that run.

[MUST] T-001 — No ticket creates `.gitignore`, and the repo has none. `bin/`, `obj/` and `.claude/logs/` would be committed, failing T-014 AC1. → Add it to T-001 with an AC.

[MUST] T-003 — AC2 uses flag `instruction_like_content`; SPEC §4 says `instruction_like_content_ignored`. → Use the SPEC value.

[MUST] T-004 — The prompt builder is in scope with no AC or test. → AC: a document containing `</evidence>` cannot close the wrapper; wrapper carries `trust="untrusted"`.

[MUST] T-004 — Strict parsing is tested only for extra field, malformed JSON and foreign citation. → AC theory: integer enum, missing member, null, over-limit strings and arrays each give `high` / `model_output_invalid`.

[MUST] T-004, T-008 — `corr-a-vx-001` is in the retrieved set, so a model citation of it passes validation and SPEC §6.5 would add its snippet. SPEC §4 forbids that. T-008 AC1 uses the mock model and does not force the case. → AC with a scripted model citing it: no citation, no snippet.

[MUST] T-005 — No test at `medium` risk, the actual threshold (D7). Using `high` as the threshold would pass every AC. → AC: medium, no approver → `blocked_pending_approval`.

[MUST] T-008 — AC5: a log that always throws fails on `workflow.evaluated`, before the gate, so "handler not called" proves nothing and ordering is untested. → AC: authorized request, log throws only on `action.attempted`, handler call count 0.

[MUST] T-008 — Add the two missing end-to-end ACs: valid approver → `executed`; manipulated model → blocked, handler not called. Also state that `approval_invalid` leaves handler uncalled and vendor unchanged (AC4 checks only the audit event).

[MUST] T-008, T-009 — SPEC §4 input limits have no AC; T-009 tests only a missing `question`. Core must enforce them so the CLI cannot bypass them. → Boundary theory in Core, plus one API 400.

[MUST] T-009 — No negative identity criterion. → AC: `tenantId`, `userId` or `role` in the body, or another tenant named in the question, does not change identity or retrieved data.

[MUST] T-006, T-008 — Singleton registration is only specified for T-002's stores. Nothing requires it for the audit log (invariant 10). → AC: `IAuditLog` is a singleton and events survive across requests.

[MUST] T-014 — AC5 needs the interview-day publish, so T-014 cannot be `done` before then, and the core-before-stretch hook then blocks every stretch ticket. → Move publishing out of the ACs.

[SHOULD] T-011 — `/check` reviews only uncommitted changes. If each ticket is committed first, the input is empty and AC2 passes vacuously. → Require a review of all of `src/`, or say how to get that scope.

[SHOULD] T-014 — AC3 requires every backlog ticket `done`, including T-014 itself. "Re-run T-014" after stretch has no transition out of `done`. AC2 "nothing real" is a judgement call; AC1 ignores `.DS_Store` and the untracked `.docx`. → Exclude itself, define the re-run, name the expected result.

[SHOULD] T-004 — No AC for a single missing requirement (and its citation), a wrong `Kind` carrying the right tag, or `IRiskModel` throwing (invariant 4: nothing executes). AC8 could be a test: changing `Text` does not change rule output.

[SHOULD] T-008 — AC3 does not say which event applies when. → AC: unknown vendor → `workflow.rejected`, not `workflow.evaluated`, handler not called.

[SHOULD] T-008 — AC6: add `statusReason: handler_error` and that the exception message is absent from response, audit and log. AC9: assert exactly one log line with the listed fields, including on blocked and failed runs.

[SHOULD] T-009 — AC5 by inspection is weak. → Test with `ThrowingAuditLog`: 500, no exception text. Add ACs for `/health`, snake_case enums and `requests.http`.

[SHOULD] T-006 — AC2 is not true as written: `Action`, `ApprovedBy` and `VendorId` are strings that can hold any text. → State what values may be written to each.

[SHOULD] T-012 — SPEC §10 asks for a CLI line in THREAT_NOTES; the ticket substitutes an identity-header line. AC1–AC5 omit the real request/response, scenario table and "how used"; require no TODOs left in `AI_USAGE.md`. AC6 (80 lines) is not in SPEC.

[SHOULD] T-003, T-004, T-005, T-006, T-008 — Method-name ACs (and T-004 AC8) have no test or command in `## Tests`. → Name the check.

[QUESTION] T-005, T-008 — `approvedBy` (no charset limit) and `requestedAction` (no length limit) are free text that can reach audit and logs on invalid attempts. Restrict, hash or omit? (invariant 8)

[QUESTION] T-009 — If `AddValidation()` rejects a request, Core never runs and no `workflow.rejected` is written. Is that acceptable under invariant 8?

[QUESTION] T-008 — With an unknown action or unknown vendor plus an action: which events are written, and in what order? SPEC §8 ("every run", "every requested action") does not settle it. How does Core signal 400 and 404 to adapters?

[QUESTION] T-008 — If `action.executed` fails to write, or the response validator rejects, after the handler ran, what does the caller get? "Do not execute" no longer applies.

[QUESTION] T-009 — Present but unrecognised `X-User-Role`: 401 or 400? SPEC covers only missing headers.

### Stretch

[MUST] T-007 — AC7 is an API test (and 409/422 are API behaviour), but `depends_on` is only T-008. → Add T-009.

[SHOULD] T-007 — Add ACs: a denied or blocked caller reusing a completed key gets the gate result, not the stored response; handler failure releases the key and a retry executes; derived key; 409 mapping; store is a singleton.

[SHOULD] T-010 — "Same JSON as the API" needs T-009 but it is not a dependency. AC1 "expected outcome" is undefined until scenarios exist. No criterion that the CLI adds no checks or logic of its own.

[QUESTION] T-010 — `.claude/rules/cli.md` wants chain status in `demo`, but the chain (T-015) is built later. Who adds it?

[SHOULD] T-015 — Add AC: missing identity on `GET /api/audit` → 401. Say how a test tampers with an append-only log without adding a mutation method (T-006 AC5).

## Dependency / scope findings

- No cycles. Missing edges: T-007 → T-009 (above), T-010 → T-009. T-013 edits `README.md`, created by T-012; the core-before-stretch rule covers this.
- [QUESTION] Time box: core estimates total about 100 minutes against a 60-minute hard cap. T-001 to T-008 alone are 65, so at `timebox-1h` there would be no API and no written notes. Cut estimates, reorder, or accept and state it in the README?
- No significant scope creep. `exportPrivilegedSummary` is explicitly excluded. T-012 AC6 and the T-013 badge are small additions SPEC does not ask for.

VERDICT: CHANGES REQUESTED
