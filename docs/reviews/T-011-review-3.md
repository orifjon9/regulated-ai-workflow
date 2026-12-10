# T-011 review 3
Build: succeeded, 0 warnings, 0 errors | Tests: 194 passed, 0 failed, 0 skipped

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 table in the log maps each required test and each core row of SPEC §9 to a passing test | FAIL | The tests exist and pass. `OrchestratorTests.cs:38` QuestionOnly_NotRequested asserts not_requested, null requiresApproval, only `workflow.evaluated` audited and no handler call. `OrchestratorTests.cs:506,511` ForeignCitation_Rejected and LongSnippet_Rejected cover the output-shape row. `OrchestratorTests.cs:310-327` EveryAttempt_WritesActionAttempted is a theory over blocked, denied, invalid and executed. The criterion asks for the mapping in the ticket log. The log has no new line since review 2, so the "question only" and "output shape" rows are still unmapped and the audit theory is still not named. |
| AC2 fresh `/check` has no HIGH findings | PASS | `docs/reviews/security-review-2.md` lists 4 LOW findings and no HIGH. Its verdict wording is CHANGES REQUESTED, but nothing in it is HIGH. |
| AC3 `dotnet test` passes, count recorded | PASS | I ran `dotnet test`: 194 passed, 0 failed, 0 skipped. The log records 194. |

## Scope
- The changes are `Program.cs`, `WorkflowEndpoints.cs` and gap tests in `ApiTests`, `AuditTests` and `OrchestratorTests`. All match the approved plan.
- Nothing from "Out of scope" was built. Core is unchanged.

## Invariants
- Identity comes from headers only. IDs are bounded to `^[A-Za-z0-9._-]{1,64}\z` and the check runs before body binding. A bad identity gets 401 and no audit write.
- The new tests assert fail-closed behaviour, concurrency consistency and unchanged vendor state. None weaken an existing test.
- No Core, store, logging or package changes.

## Findings
- [MUST] T-011 log, AC1 table — still no mapping for SPEC §9 "Orchestrator: question only" or "Output shape: foreign citation / over-long snippet". The audit theory is not named either. → Append one log line: question only → `QuestionOnly_NotRequested`; output shape → `ForeignCitation_Rejected`, `LongSnippet_Rejected`; audit attempt theory → `EveryAttempt_WritesActionAttempted` (blocked, denied, invalid, executed). No code change is needed.
- [SHOULD] `WorkflowEndpoints.cs:49` — `RequireIdentity` matches the path with `Ordinal`, so `/API/workflows/run` or a trailing slash skips it. An unauthenticated caller with a bad body then gets 400 before the handler's 401 safety net. → Use `OrdinalIgnoreCase` and tolerate a trailing slash, or attach the check to the route. Add a test.
- [SHOULD] `WorkflowEndpoints.cs:25` — the `Idempotency-Key` header has no length or shape bound. → Bound it like the ID headers, or have Core reject oversized keys.
- [NIT] `ApiTests.cs:89-103` — every case is percent-encoded, so each is rejected for the `%` alone and never tests the raw characters. → Add raw-character cases, or unit-test the regex.
- [NIT] `.claude/rules/api.md` lists `GET /api/audit`, which is absent. → Confirm a ticket covers it.

VERDICT: FAIL
