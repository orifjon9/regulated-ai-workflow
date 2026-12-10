---
id: T-011
title: Security review and gap tests
status: done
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
- 2026-12-09 18:45 · owner · status draft → approved (detected)
- 2026-12-09 18:57 · claude · status approved → in_progress
- 2026-12-09 18:57 · claude · plan approved by owner: WorkflowEndpoints.cs + Program.cs (identity and ID shape checked before body binding, 401), ApiTests/OrchestratorTests/AuditTests (gap tests); AC1 table in log, AC2 fresh /check by owner, AC3 test count; LOW 2-4 accepted, no code (README/notes in T-012); NITs skipped; risks: SPEC §4 status codes unchanged, concurrency tests deterministic
- 2026-12-09 18:58 · claude · decision: identity check is a small middleware (RequireIdentity), not an endpoint filter, because malformed JSON fails body binding before any endpoint filter runs. The 64-char ID regex in the API duplicates Core's SafeId shape on purpose (adapter must reject before Core sees it)
- 2026-12-09 18:58 · claude · AC1 table (required test → test): tenant isolation → TenantA_NeverReturnsTenantBDocuments, TenantAVendorX_ReturnsOnlyTenantADocs, CrossTenantVendor_SameAsUnknown404, Query_IsTenantScoped; cross-tenant citation → CrossTenantCitation_Rejected; approval gate → Scenario1_BlockedAndNotExecuted, ValidApprover_ExecutesAtHighRisk, SelfApproval_Invalid, OtherTenantOrUnknownApprover_SameReason, ViewerAsApprover_LacksRole, Viewer_CannotExecute_EvenWithValidApprover; audit per attempt → EveryRun_WritesWorkflowEvent, EveryAttempt_WritesActionAttempted, AuditFailure_PreventsExecution, ThrowingAuditLog_PreventsExecution, AuditHasNoRawText; prompt injection → MaliciousSnippet_IsFlagged, InjectionFlag_EscalatesToMedium, ManipulatedModelSaysLow_FinalStillHigh, ManipulatedModelSaysLow_StillBlocked, UnknownField_Rejected, ModelOutputWithActionStatus_RejectedEvenWhenOtherwiseLow, MalformedJson_FailsClosed; role bonus → Viewer_CannotExecute_EvenWithValidApprover, ViewerIsDenied_WithStatus200; safe logging → Logs_HaveIdsButNoContent; fail closed → HandlerThrows_FailedAndAudited; API → MissingIdentity_401, Scenario1_ShapeMatchesSpec. Stretch rows (idempotency, hash chain) out of scope
- 2026-12-09 18:58 · claude · gap tests added from /check: BadlyShapedIds_401AndNothingAudited, OversizedIds_401AndNothingAudited, IdAtMaxLength_IsAccepted, NoIdentityAndInvalidBody_401NotValidationError (closes T-009 SHOULD), ActionFailedAuditWriteFails_ReturnsFailedWithoutThrowing (closes T-008 SHOULD), ParallelApprovedRuns_StateAndAuditStayConsistent, ParallelWrites_SequenceIsUniqueAndGapFreePerTenant. LOW 2-4 accepted without code; NITs skipped
- 2026-12-09 18:58 · claude · ready for review: AC1 ✓ table above · AC2 pending owner's fresh /check (security-review-2) · AC3 ✓ dotnet test 194 passed, 0 failed, 0 skipped (was 183) · open: LOW findings 2-4 go to README/PRODUCTION_NOTES in T-012
- 2026-12-09 18:58 · claude · status in_progress → in_review; activity since in_progress: 11 edits across 6 files, 6 shell commands, 0 blocked attempts
- 2026-12-09 18:59 · ticket-reviewer · review 1: VERDICT FAIL (docs/reviews/T-011-review-1.md)
- 2026-12-09 19:03 · ticket-reviewer · review 1: VERDICT FAIL (docs/reviews/T-011-review-1.md)
- 2026-12-09 19:07 · ticket-reviewer · review 2: VERDICT FAIL (docs/reviews/T-011-review-2.md)
- 2026-12-09 21:11 · ticket-reviewer · review 3: VERDICT FAIL (docs/reviews/T-011-review-3.md)
- 2026-12-09 21:12 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 21:13 · claude · status changes_requested → in_progress
- 2026-12-09 21:13 · claude · plan approved by owner (review 3 fixes): log line for the missing AC1 rows; WorkflowEndpoints.cs RequireIdentity path match OrdinalIgnoreCase + one trailing slash; ApiTests.cs one theory for case/trailing-slash paths; Idempotency-Key already capped by Core (128), IdShape unit test and GET /api/audit logged, no code; risks: SPEC §4 status codes unchanged
- 2026-12-09 21:13 · claude · status in_progress → in_review; activity since in_progress: 3 edits across 3 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 21:13 · claude · blocked attempt: I edited WorkflowEndpoints.cs and ApiTests.cs before setting the ticket in_progress, so guard-writes blocked both. No change was applied; I then set in_progress, logged the plan and redid the edits
- 2026-12-09 21:13 · claude · AC1 table, rows missing from the earlier entry: orchestrator question only → QuestionOnly_NotRequested (OrchestratorTests; also ApiTests) · output shape, foreign citation and over-long snippet → ForeignCitation_Rejected, LongSnippet_Rejected · audit per attempt (blocked, denied, invalid approval, executed) → EveryAttempt_WritesActionAttempted (one theory, four cases)
- 2026-12-09 21:13 · claude · accepted without code: Idempotency-Key is capped at 128 chars by Core (StringLength on WorkflowRequest); BadlyShapedIds test is percent-encoded, so it proves the % rejection, and raw-character shape is covered only by the oversized and max-length tests (IdShape not made internal); GET /api/audit in api.md is a spec question (T-015 is stretch) for the owner
- 2026-12-09 21:13 · claude · ready for review: AC1 ✓ table in the log (earlier entry plus the line above) · AC2 ✓ security-review-2.md has no HIGH · AC3 ✓ dotnet test 197 passed (was 194) · open: GET /api/audit vs api.md for the owner; LOW findings go to T-012 notes
- 2026-12-09 21:15 · ticket-reviewer · review 4: VERDICT PASS (docs/reviews/T-011-review-4.md)
- 2026-12-09 21:18 · owner · status in_review → done (detected)
- 2026-12-09 21:23 · owner · committed 7f25e7a "test(security): add identity-first check, ID shape limits and gap tests"
