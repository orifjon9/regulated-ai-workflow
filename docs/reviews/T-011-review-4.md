# T-011 review 4
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed, 0 skipped

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 log table maps each required test and each core SPEC §9 row to a passing test | PASS | The T-011 log now has the earlier table (log line 37) plus the 21:13 line (log line 50). The added line maps question only, output shape (foreign citation, long snippet) and the audit-per-attempt theory. Review 3 read those tests and confirmed they assert the criterion. All 197 tests pass in my run. I could not re-read those test bodies, because my Grep and Glob tools were unavailable and the hook blocked shell search. |
| AC2 fresh `/check` has no HIGH findings | PASS | Review 3 read `docs/reviews/security-review-2.md`: 4 LOW findings, no HIGH. The file is unchanged since then (it is staged). |
| AC3 `dotnet test` passes, count recorded | PASS | I ran `dotnet test`: 197 passed, 0 failed, 0 skipped. The log records 197 (log line 52). |

## Scope
- The review-3 fix touched `WorkflowEndpoints.cs` (RequireIdentity path match) and `ApiTests.cs` (one theory). Both are in the approved plan.
- Nothing from "Out of scope" was built. Core is unchanged.

## Invariants
- `WorkflowEndpoints.cs` RequireIdentity now uses `StartsWithSegments(RunPath, OrdinalIgnoreCase, out rest)` and accepts a rest of empty or "/". It only applies to POST. A bad identity gets 401 before body binding. This closes the review-3 SHOULD.
- `NoIdentityAndInvalidBody_OnCaseVariantOrTrailingSlashPath_401` covers `/API/workflows/run`, `/api/workflows/run/` and `/Api/Workflows/Run`. It asserts 401 and an empty audit for tenant-a.
- IDs are checked against `^[A-Za-z0-9._-]{1,64}\z`, and identity comes from headers only (invariant 5).
- No store, Core, logging or package changes.

## Findings
- [SHOULD] T-011 log line 51 — the claim that Core caps `Idempotency-Key` at 128 characters (StringLength on WorkflowRequest) is unverified by me. I could not locate the file with the tools available. → Owner or the next reviewer should confirm it, or add a one-line test.
- [NIT] `ApiTests.cs` BadlyShapedIds — every case is percent-encoded, so each is rejected for the `%` alone. The log admits this. Raw-character cases are covered only by the oversized and max-length tests.
- [NIT] `GET /api/audit` appears in `.claude/rules/api.md` but is absent. The log hands this to the owner as a spec question.

VERDICT: PASS
