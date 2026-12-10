# T-011 review 2
Build: succeeded, 0 warnings, 0 errors | Tests: 194 passed, 0 failed, 0 skipped

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 mapping table covers required tests and every core row of SPEC §9 | FAIL | The table (T-011 log, 2026-12-09 18:58) has no entry for two core §9 rows: "Orchestrator: question only -> not_requested, requiresApproval null, no action.attempted" and "Output shape: response validator rejects a foreign citation and an over-long snippet". The "audit per attempt" row is mapped to separate tests, but I could not confirm that one test covers blocked, denied, invalid and executed. I could not grep the test tree (shell hook blocked `git grep`, and Grep is unavailable), so I could not check whether tests for the two rows exist or whether older names in the table exist. The new gap tests I read in the diff do assert their criteria. |
| AC2 fresh `/check` has no HIGH findings | PASS | `docs/reviews/security-review-2.md` ran on the 194-test state and covers the T-011 diff. It lists only 4 LOW findings and no HIGH. Its verdict line reads CHANGES REQUESTED, but that is the security reviewer's wording and nothing in it is HIGH. |
| AC3 `dotnet test` passes, count recorded | PASS | I ran `dotnet test`: 194 passed, 0 failed, 0 skipped. The log records 194 (was 183). |

## Scope
- Changes: `Program.cs`, `WorkflowEndpoints.cs` (RequireIdentity middleware, 64-char ID shape), and gap tests in `ApiTests`, `AuditTests`, `OrchestratorTests`. These match the approved plan.
- Nothing from "Out of scope" was built. The T-009 ticket edit is log only (not inspected).

## Invariants
- 5 and trust boundary: identity comes only from headers. The regex `^[A-Za-z0-9._-]{1,64}\z` has no newline bypass. Bad identity returns 401 before binding and before any audit write.
- 4 and 8: `ActionFailedAuditWriteFails_ReturnsFailedWithoutThrowing` asserts `Failed`, handler called once, only two events and vendor unchanged.
- 10: no singleton changes. The concurrency tests assert unique, gap-free sequences.
- 11: the 404 path is unchanged.

## Findings
- [MUST] T-011 log, AC1 table — no mapping for the "Orchestrator: question only" row and the "Output shape: foreign citation / over-long snippet" row of SPEC §9. -> Append a log line mapping both to passing tests. If no such tests exist, add them.
- [SHOULD] T-011 log, AC1 table — name one test per case of the audit theory (blocked, denied, invalid, executed), or confirm the theory's name. The table lists only the first two tests, which I could not confirm.
- [SHOULD] `WorkflowEndpoints.cs:49` — `RequireIdentity` uses `Ordinal` path matching, but routing is case-insensitive and accepts a trailing slash. A request to `/API/workflows/run` with no identity and a bad body gets 400 first. This is a LOW finding from security-review-2. -> Use `OrdinalIgnoreCase` and tolerate a trailing slash, or attach the check to the route.
- [NIT] `ApiTests.cs:89-103` — the percent-encoded inputs are rejected because they contain `%`, so the raw space, slash and non-ASCII cases never reach the regex. This is a LOW finding from security-review-2.

VERDICT: FAIL
