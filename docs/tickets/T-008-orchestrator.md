---
id: T-008
title: Orchestrator, response contract and safe logging
status: draft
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
- [ ] AC1 — scenario 1 (alice, vendor-x, markVendorApproved, no approver) → `high`, `blocked_pending_approval`, handler not called, vendor status unchanged, `corr-a-vx-001` in `securityFlags` and not in `citations`.
- [ ] AC2 — question only (no action) → `not_requested`, `requiresApproval: null`, one `workflow.evaluated` event, no `action.attempted`.
- [ ] AC3 — every run writes `workflow.evaluated` (or `workflow.rejected`).
- [ ] AC4 — every requested action writes `action.attempted` with its outcome (theory: blocked, denied, invalid, executed).
- [ ] AC5 — `action.attempted` is written before the handler runs; with `ThrowingAuditLog` the handler is never called.
- [ ] AC6 — a throwing handler → `failed`, `action.failed` written.
- [ ] AC7 — viewer carol with valid approver bob, end to end → `denied_unauthorized`, handler not called, attempt audited.
- [ ] AC8 — serialized audit events contain neither the question text nor any document text.
- [ ] AC9 — captured log output contains neither the question text nor any document text, and contains the runId.
- [ ] AC10 — the validator rejects a response with a citation not retrieved in this run, and one with a 300-char snippet.
- [ ] AC11 — scenarios 9 (vendor-y) and 10 (tenant-b vendor-x) execute without approval.
- [ ] AC12 — the orchestrator method is named `RunWorkflowAsync` (matches the brief's `runWorkflow`).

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
