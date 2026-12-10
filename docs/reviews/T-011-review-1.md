# T-011 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 194 passed, 0 failed, 0 skipped

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 mapping table covers required tests and core SPEC §9 rows | PASS (partial verification) | The table is in the T-011 log (2026-12-09 18:58). The full suite passes (194). I read the new gap tests in the diff and they assert the criterion. `NoIdentityAndInvalidBody_401NotValidationError` checks that a bad body without identity gets 401 and the body is not echoed. `ActionFailedAuditWriteFails_ReturnsFailedWithoutThrowing` checks that the handler ran once, that only two events exist, and that the vendor is unchanged. I could not grep the test tree for every older test name in the table because the shell hook blocked it. Those names are unverified by me. |
| AC2 a fresh `/check` after the changes has no HIGH findings | FAIL | The only security report is `docs/reviews/security-review-1.md`. It ran against 183 tests and states "no code changes", so it predates this diff (the `RequireIdentity` middleware and the new tests). The log says "AC2 pending owner's fresh /check (security-review-2)". `security-review-2.md` does not exist. The criterion has no evidence. |
| AC3 `dotnet test` passes and the count is recorded | PASS | I ran `dotnet test`: 194 passed, 0 failed, 0 skipped. The log records 194 (was 183). |

## Scope
- The changes are `Program.cs` and `WorkflowEndpoints.cs` (identity and ID-shape check before body binding), plus gap tests in `ApiTests`, `AuditTests` and `OrchestratorTests`. These match the approved plan in the log.
- Nothing from "Out of scope" was built.
- The edit to `docs/tickets/T-009-api.md` is a log or status change. I did not inspect it.

## Invariants
- Invariant 5 and the API trust boundary: `RequireIdentity` rejects bad identity with 401 before any binding or audit. The tenant comes from the header only. The ID regex is `^[A-Za-z0-9._-]{1,64}\z`, which blocks unbounded audit keys.
- Invariant 8: the `OversizedIds` and `BadlyShapedIds` tests assert that nothing is audited.
- Fail closed: `ActionFailedAuditWriteFails` returns `Failed` without throwing.
- Invariant 10: the concurrency tests assert unique, gap-free sequences. I saw no singleton changes.
- Invariant 11: the 404 path is unchanged.
- The middleware matches only `POST /api/workflows/run`. This is acceptable because it is the only endpoint, and the in-handler check stays as a safety net.

## Findings
- [MUST] `docs/reviews/security-review-2.md` (missing) — AC2 requires a fresh `/check` after the changes, and none exists. Security-review-1 covers the code before the changes. → The owner runs `/check`, and it must show no HIGH findings. Then re-run `/review T-011`.
- [SHOULD] `BadlyShapedIds_401AndNothingAudited` — the inputs are percent-encoded with `Uri.EscapeDataString`, so the header contains `%20` and `%2F`. These contain `%`, which the regex rejects. The test passes, but it does not send an actual space, slash or non-ASCII character. → Acceptable as is, but note the limitation. A raw-header test is optional.
- [NIT] The shell hook blocked my attempt to confirm that the AC1 table test names exist (a grep loop). → The owner can spot-check them.

VERDICT: FAIL
