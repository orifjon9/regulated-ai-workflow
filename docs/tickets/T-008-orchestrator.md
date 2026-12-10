---
id: T-008
title: Orchestrator, response contract and safe logging
status: done
tier: core
depends_on: [T-004, T-005, T-006]
spec: ["Brief: runWorkflow, response JSON, required tests", "SPEC §4", "SPEC §8", "SPEC §9", "docs/ARCHITECTURE.md Request flow", "CLAUDE.md invariants 4, 8"]
estimate: 15m
---
## Goal
`runWorkflow`: one fixed pipeline that wires the components, writes audit before execution, logs safely, and
returns a validated `WorkflowResponse`.

## In scope
- `WorkflowOrchestrator.RunWorkflowAsync(WorkflowRequest, CancellationToken)`: validate → `SearchEvidence` →
  `EvaluateRisk` → audit `workflow.evaluated` → `RequestOrVerifyApproval` → audit `action.attempted` →
  `ExecuteMockAction` → audit `action.executed` → respond.
- `workflow.rejected` for unknown vendor and invalid input; `action.attempted` with `unknown_action` for unknown actions.
- Fail closed: if `WriteAuditEvent` throws, the handler is not called and the run fails.
- Handler failure → audit `action.failed`, `actionStatus: failed`.
- No action requested → `actionStatus: not_requested`, `requiresApproval: null` (D16).
- `WorkflowResponseValidator`: enums valid, reasons non-empty, citation IDs from this run, snippets ≤ 200 chars,
  `auditEventIds` present. A failing response is never returned (fail closed with a generic error).
- One structured `ILogger` line per run: runId, tenantId, vendorId, final risk, action, outcome. No question,
  snippet or document text.

## Out of scope
- Idempotency (T-007, stretch). HTTP and CLI concerns (T-009, T-010).

## Acceptance criteria
- [x] AC1 — scenario 1 (alice, vendor-x, markVendorApproved, no approver) → `high`, `blocked_pending_approval`, handler not called, vendor status unchanged, `corr-a-vx-001` in `securityFlags` and not in `citations`.
- [x] AC2 — question only (no action) → `not_requested`, `requiresApproval: null`, one `workflow.evaluated` event, no `action.attempted`.
- [x] AC3 — every run writes `workflow.evaluated` (or `workflow.rejected`).
- [x] AC4 — every requested action writes `action.attempted` with its outcome (theory: blocked, denied, invalid, executed).
- [x] AC5 — `action.attempted` is written before the handler runs; with `ThrowingAuditLog` the handler is never called.
- [x] AC6 — a throwing handler → `failed`, `action.failed` written.
- [x] AC7 — viewer carol with valid approver bob, end to end → `denied_unauthorized`, handler not called, attempt audited.
- [x] AC8 — serialized audit events contain neither the question text nor any document text.
- [x] AC9 — captured log output contains neither the question text nor any document text, and contains the runId.
- [x] AC10 — the validator rejects a response with a citation not retrieved in this run, and one with a 300-char snippet.
- [x] AC11 — scenarios 9 (vendor-y) and 10 (tenant-b vendor-x) execute without approval.
- [x] AC12 — the orchestrator method is named `RunWorkflowAsync` (matches the brief's `runWorkflow`).

## Tests
- `OrchestratorTests.Scenario1_BlockedAndNotExecuted` → AC1
- `OrchestratorTests.QuestionOnly_NotRequested` → AC2
- `AuditFlowTests.EveryRun_WritesWorkflowEvent` → AC3
- `AuditFlowTests.EveryAttempt_WritesActionAttempted` (theory) → AC4
- `AuditFlowTests.AuditFailure_PreventsExecution` → AC5
- `OrchestratorTests.HandlerThrows_FailedAndAudited` → AC6
- `RbacTests.Viewer_CannotExecute_EvenWithValidApprover` → AC7
- `AuditFlowTests.AuditHasNoRawText` → AC8
- `SafeLoggingTests.Logs_HaveIdsButNoContent` (capturing `ILogger`) → AC9
- `ResponseValidatorTests.ForeignCitation_Rejected`, `LongSnippet_Rejected` → AC10
- `OrchestratorTests.LowRisk_ExecutesWithoutApproval` (theory) → AC11

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 08:35 · owner · status draft → approved (detected)
- 2026-12-09 17:26 · claude · plan approved by owner: Core Workflow/WorkflowResponse.cs (WorkflowResponse, WorkflowResult Completed/Rejected/Failed, RejectionKind), WorkflowResponseValidator.cs, WorkflowOrchestrator.cs, StatusReason.HandlerError, DI, Core.csproj gets Microsoft.Extensions.Logging.Abstractions (owner chose option A and allow-listed it); tests OrchestratorTests.cs + OrchestratorTestHost.cs; AC1-12 → the ticket's named tests plus extras; risks: flag code stays instruction_like_content (SPEC §4 example differs), scenarios 9/10 read as low-risk vendor-y and tenant-b vendor-x, audit fields sanitized (invalid placeholders, unknown action name not stored), blank tenant/user rejected without audit, audit failure after execution returns Failed
- 2026-12-09 17:26 · claude · status approved → in_progress
- 2026-12-09 17:30 · claude · decision: RunWorkflowAsync returns WorkflowResult = Completed(WorkflowResponse) | Rejected(RunId, InvalidRequest|UnknownAction|VendorNotFound) | Failed(RunId); T-009 maps these to 200, 400/400/404 and a generic 500. Failed covers any exception before or after execution (type name logged, never the message) and a response that fails the validator. Cancellation propagates.
- 2026-12-09 17:30 · claude · decision: caller-controlled strings reach audit and logs only if they match ^[A-Za-z0-9._-]{1,64}\z, otherwise the placeholder invalid is stored: vendorId, userId, approvedBy, tenantId in logs. An unknown action name is never stored (Action null, code unknown_action). Blank tenant or user returns Rejected(InvalidRequest) with no audit event, since there is nothing to attribute it to. These go slightly beyond SPEC §8, which lists the raw claims.
- 2026-12-09 17:30 · claude · decision: unknown action is found after evaluation, so an unknown vendor still wins (404). It writes workflow.evaluated then action.attempted (unknown_action) and returns Rejected(UnknownAction). approvedBy at low risk is ignored and noted with reason code approved_by_ignored on the attempt event. StatusReason gained HandlerError. Flag code stays instruction_like_content; the SPEC §4 example still says instruction_like_content_ignored (owner to settle via /spec-change).
- 2026-12-09 17:30 · claude · decision: AC11 scenarios 9 and 10 are not defined in the SPEC; read as low-risk tenant-a/vendor-y and tenant-b/vendor-x requested by an analyst without an approver. Core.csproj gained Microsoft.Extensions.Logging.Abstractions 10.0.0 (owner allow-listed it). Known limit, covered by AuditFailureAfterExecution_ReturnsFailedButAttemptIsOnRecord: if the final action.executed write fails, the handler already ran, the caller gets Failed and the attempt event exists; production needs an outbox or reconciliation.
- 2026-12-09 17:30 · claude · deviation: tests are in tests/RegulatedWorkflow.Tests/OrchestratorTests.cs (OrchestratorTests, AuditFlowTests, RbacTests, SafeLoggingTests, ResponseValidatorTests) with the pipeline helper in OrchestratorTestHost.cs (CapturingLogger, DecoratingHandler, ThrowingHandler, FailingAuditLog, OrchestratorHost). Extra tests cover valid approver at high risk, manipulated and malformed model output end to end, cross-tenant vendor equals unknown, invalid input and identity, unknown action, audit failure on the 1st/2nd/3rd write, per-tenant audit, log line count, cancellation and DI resolution.
- 2026-12-09 17:30 · claude · ready for review: AC1 ✓ OrchestratorTests.Scenario1_BlockedAndNotExecuted · AC2 ✓ QuestionOnly_NotRequested · AC3 ✓ AuditFlowTests.EveryRun_WritesWorkflowEvent (5 cases) · AC4 ✓ EveryAttempt_WritesActionAttempted (4 cases) · AC5 ✓ AuditFailure_PreventsExecution, ThrowingAuditLog_PreventsExecution, AttemptIsWrittenBeforeTheHandlerRuns · AC6 ✓ HandlerThrows_FailedAndAudited · AC7 ✓ RbacTests.Viewer_CannotExecute_EvenWithValidApprover · AC8 ✓ AuditFlowTests.AuditHasNoRawText · AC9 ✓ SafeLoggingTests.Logs_HaveIdsButNoContent · AC10 ✓ ResponseValidatorTests.ForeignCitation_Rejected, LongSnippet_Rejected · AC11 ✓ OrchestratorTests.LowRisk_ExecutesWithoutApproval (2 cases) · AC12 ✓ tests call RunWorkflowAsync · 156 tests passing, 0 warnings · open: flag-code naming vs SPEC §4, T-005 NIT (handler-not-called) is covered here, audit-after-execution limit for the notes
- 2026-12-09 17:30 · claude · status in_progress → in_review; activity since in_progress: 23 edits across 9 files, 4 shell commands, 0 blocked attempts
- 2026-12-09 17:46 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-008-review-1.md)
- 2026-12-09 17:47 · owner · status in_review → done (detected)
- 2026-12-09 17:57 · owner · committed f51c3b4 "feat(core): add workflow orchestrator, response validator and safe logging"
