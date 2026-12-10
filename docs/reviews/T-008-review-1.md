# T-008 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 156 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 | PASS | `OrchestratorTests.Scenario1_BlockedAndNotExecuted` (OrchestratorTests.cs:19): high, blocked_pending_approval, `Handler.Calls == 0`, vendor still PendingReview, single flag `corr-a-vx-001`, not in citations. |
| AC2 | PASS | `QuestionOnly_NotRequested` (:38): not_requested, RequiresApproval null, events == [WorkflowEvaluated] only, handler 0 calls. |
| AC3 | PASS | `AuditFlowTests.EveryRun_WritesWorkflowEvent` (:257), 5 cases, first event is evaluated or rejected and exactly one such event. Code: WorkflowOrchestrator.cs:83, :115. |
| AC4 | PASS | `EveryAttempt_WritesActionAttempted` (:281): blocked, denied, invalid, executed. Each asserts the attempted outcome and handler calls (0 unless executed). |
| AC5 | PASS | `AttemptIsWrittenBeforeTheHandlerRuns` (:296) records the audit state seen inside the handler. `AuditFailure_PreventsExecution` (fail on write 1 and 2) and `ThrowingAuditLog_PreventsExecution` assert Failed, handler 0 calls, vendor unchanged. Code: attempt written at :164, executor at :172. |
| AC6 | PASS | `HandlerThrows_FailedAndAudited` (:121): Failed, handler_error, events end with ActionFailed, vendor unchanged, exception message absent from response, audit and logs. |
| AC7 | PASS | `RbacTests.Viewer_CannotExecute_EvenWithValidApprover` (:383): denied_unauthorized, handler 0 calls, vendor unchanged, attempt audited. |
| AC8 | PASS | `AuditHasNoRawText` (:346): question, hostile approver and all seed document texts are absent from the serialized events. |
| AC9 | PASS | `SafeLoggingTests.Logs_HaveIdsButNoContent` (:414): exactly one line, contains runId, tenant and vendor, and no question, hostile approver or document text. |
| AC10 | PASS | `ForeignCitation_Rejected` and `LongSnippet_Rejected` (:472, :477) assert the validator codes. `RealResponse_HasNoProblems` is a positive control. |
| AC11 | PASS | `LowRisk_ExecutesWithoutApproval` (:67): vendor-y/tenant-a and vendor-x/tenant-b are low risk and executed without approver, and no other vendor changed. Scenarios 9 and 10 are interpreted by the implementer (logged). |
| AC12 | PASS | `WorkflowOrchestrator.RunWorkflowAsync` (:39). |

## Scope
- In scope: `Core/Workflow/*` (3 files), `StatusReason.HandlerError` in Enums.cs, DI registration, Core.csproj package `Microsoft.Extensions.Logging.Abstractions`. The ticket log says the owner allow-listed it.
- Idempotency, HTTP and CLI were not built (out of scope respected). `IdempotentReplay` is always false, which is fine.
- `.claude/hooks/guard-writes.mjs` and the T-006 and T-007 tickets are modified in the working tree but are outside T-008. Likely owner or hook changes; the owner should check they are intended.

## Invariants
- 1 and 3: the gate and risk evaluator decide; the orchestrator only maps outcomes. OK.
- 4: any exception before execution gives Failed with the handler not reached. Cancellation propagates. A validator failure gives Failed. Unknown action is rejected. OK.
- 5 and 11: the vendor lookup uses the request tenant, and cross-tenant and unknown vendors take the same path (`CrossTenantVendor_SameAsUnknown_AndAudited`). OK.
- 6: the validator checks citations against retrieved documents and that snippets come from the store. OK.
- 8: attempt written before execution. Caller strings pass `SafeId` before reaching audit or logs. The exception type name is logged, not the message. OK.
- 9 and 10: not applicable in this ticket.
- Known limit, documented and tested (`AuditFailureAfterExecution_ReturnsFailedButAttemptIsOnRecord`): if the final `action.executed` write fails, the handler has already run and the caller gets Failed.

## Findings
- [SHOULD] WorkflowOrchestrator.cs:180 — a failure of the `action.failed` write after a handler error falls to the generic catch. That is acceptable, but no test covers it. → optionally add one.
- [NIT] OrchestratorTests.cs:504 — stray double space in `new(  "soc2-b-vx-001", ...)`.
- [NIT] SPEC §4 flag-code naming (`instruction_like_content` vs `_ignored`) is open per the log. The owner should settle it via /spec-change.

VERDICT: PASS
