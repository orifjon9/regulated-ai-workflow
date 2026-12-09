---
id: T-005
title: Action registry, approval gate, RBAC and mock execution
status: done
tier: core
depends_on: [T-002]
spec: ["Brief: requestOrVerifyApproval, executeMockAction", "SPEC §2", "SPEC §7", "CLAUDE.md invariants 1, 7"]
estimate: 10m
---
## Goal
`requestOrVerifyApproval` and `executeMockAction`: a risky action is allowed only for permitted roles and,
at or above its threshold, only with a verified approver from the same tenant.

## In scope
- `ActionDefinition(Name, ApprovalThreshold, AllowedRequesterRoles, Handler)`, `ActionRegistry` (ordinal,
  case-sensitive) with `markVendorApproved` only (threshold `medium`, requesters analyst + approver).
- `IActionHandler`; `MarkVendorApprovedHandler` sets the vendor's status in its tenant.
- `ApprovalGate.RequestOrVerifyApproval(request, action, finalRisk)` with the exact check order in SPEC §7.
- `ActionExecutor.ExecuteMockAction(action, request, verifiedApprover)` — calls the handler (`IActionHandler.HandleAsync(request, verifiedApprover, ct)`); no I/O. `verifiedApprover` comes from the gate, never from `request.ApprovedBy`.
- Test fake `CountingActionHandler`.

## Out of scope
- Wiring gate → audit → executor (T-008). `exportPrivilegedSummary`.

## Acceptance criteria
- [x] AC1 — high risk, no `approvedBy` → `blocked_pending_approval`.
- [x] AC2 — high risk, `approvedBy: bob` (tenant-a approver), requester alice → authorized.
- [x] AC3 — bob approving his own request → `approval_invalid` / `self_approval`; alice (analyst) approving herself → `approval_invalid` / `approver_lacks_role`, per the SPEC §7 order (role check before self check).
- [x] AC4 — `approvedBy: frank` (tenant-b) and `approvedBy: ghost` (unknown) → both `approval_invalid` / `approver_not_found`.
- [x] AC5 — `approvedBy: carol` (viewer) → `approval_invalid` / `approver_lacks_role`.
- [x] AC6 — requester carol (viewer) with `approvedBy: bob` → `denied_unauthorized` / `role_not_permitted` (role checked first).
- [x] AC7 — low risk, analyst, no approver → authorized without approval.
- [x] AC8 — unknown action name (and different casing, `MarkVendorApproved`) → not found in the registry.
- [x] AC9 — `ExecuteMockAction` with `markVendorApproved` changes vendor status only in the request's tenant.
- [x] AC10 — public methods are named `RequestOrVerifyApproval` and `ExecuteMockAction` (match the brief).

## Tests
- `ApprovalGateTests` — one test per AC1–AC7 (AC4 as a theory)
- `ActionRegistryTests.UnknownOrWrongCase_NotFound` → AC8
- `ActionExecutorTests.MarkVendorApproved_ChangesOnlyOwnTenant` → AC9

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 00:04 · owner · status draft → approved (detected)
- 2026-12-09 00:09 · claude · plan approved by owner: Core Actions/ActionDefinition.cs, ActionRegistry.cs, MarkVendorApprovedHandler.cs, ApprovalGate.cs, ActionExecutor.cs, StatusReason enum, DI registration; tests ActionTests.cs + CountingActionHandler; AC1-10 → named tests; owner decision: keep SPEC §7 order (role before self), so AC3 self_approval is tested with requester bob approving bob, and alice approving alice is pinned as approver_lacks_role; risks: ExecuteMockAction takes a third verifiedApprover parameter, GateOutcome separate from ActionStatus, handler exceptions propagate to T-008
- 2026-12-09 00:09 · claude · status approved → in_progress
- 2026-12-09 00:10 · claude · decision: GateDecision(Outcome, Reason?, ApprovalRequired, VerifiedApprover?) with a separate GateOutcome enum; StatusReason enum added to Domain/Enums.cs (handler_error left for T-008). ExecuteMockAction(action, request, verifiedApprover, ct) and IActionHandler.HandleAsync(request, verifiedApprover, ct) take the verified approver, so the result never echoes the untrusted approvedBy claim. A missing vendor in MarkVendorApprovedHandler throws InvalidOperationException (T-008 maps it to failed). Registry is built in AddRegulatedWorkflowCore with markVendorApproved only.
- 2026-12-09 00:10 · claude · AC3 not ticked: literal AC3 (alice approves alice → self_approval) contradicts the SPEC §7 order the owner chose to keep; alice is an analyst so the gate returns approver_lacks_role. Covered instead by ApprovalGateTests.SelfApproval_Invalid (bob→bob = self_approval) and AnalystApprovingSelf_LacksRole (alice→alice = approver_lacks_role). Owner to amend AC3 wording and tick it.
- 2026-12-09 00:10 · claude · deviation: tests in tests/RegulatedWorkflow.Tests/ActionTests.cs (3 classes + CountingActionHandler there, not in the helpers file). Extra tests: threshold boundary theory, low-risk bogus approvedBy ignored, viewer denied at any risk, auditor denied, tenant-scoped approver lookup, registry registration, vendor-in-other-tenant throws and changes nothing, executor passes the verified approver not the claim.
- 2026-12-09 00:10 · claude · ready for review: AC1 ✓ ApprovalGateTests.HighRisk_NoApprover_Blocked · AC2 ✓ HighRisk_ValidApprover_Authorized · AC3 ◐ SelfApproval_Invalid (bob→bob) + AnalystApprovingSelf_LacksRole, literal wording unmet by design · AC4 ✓ OtherTenantOrUnknownApprover_SameReason (2 cases) · AC5 ✓ ViewerAsApprover_LacksRole · AC6 ✓ ViewerRequester_DeniedBeforeApproverChecks · AC7 ✓ LowRisk_AnalystNoApprover_AuthorizedWithoutApproval · AC8 ✓ ActionRegistryTests.UnknownOrWrongCase_NotFound (5 cases) · AC9 ✓ ActionExecutorTests.MarkVendorApproved_ChangesOnlyOwnTenant · AC10 ✓ tests call RequestOrVerifyApproval and ExecuteMockAction · 91 tests passing, 0 warnings · open: AC3 wording
- 2026-12-09 00:10 · claude · status in_progress → in_review; activity since in_progress: 14 edits across 9 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 00:16 · ticket-reviewer · review 1: VERDICT FAIL (docs/reviews/T-005-review-1.md)
- 2026-12-09 00:17 · ticket-reviewer · review 2: VERDICT FAIL (docs/reviews/T-005-review-2.md)
- 2026-12-09 00:20 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 00:20 · ticket-reviewer · review 3: VERDICT FAIL (docs/reviews/T-005-review-3.md)
- 2026-12-09 00:23 · claude · status changes_requested → in_progress
- 2026-12-09 00:23 · claude · fix plan approved by owner: no source or test change; review 3 findings addressed: MUST (AC3 wording) and SHOULD (verifiedApprover in the ticket text) resolved by the owner's ticket amendments, code and tests already matched; NIT (callers not forced to hold an Authorized decision) deferred to T-008, which must test that the handler is not called for non-authorized outcomes
- 2026-12-09 00:23 · claude · ready for review: AC1-AC10 ✓ unchanged, tests as before; AC3 ✓ ApprovalGateTests.SelfApproval_Invalid (bob→bob self_approval) + AnalystApprovingSelf_LacksRole (alice→alice approver_lacks_role) match the amended wording · 91 tests passing, 0 warnings · open: T-008 needs the handler-not-called test
- 2026-12-09 00:23 · claude · status in_progress → in_review; activity since in_progress: 2 edits across 1 files, 1 shell commands, 0 blocked attempts
- 2026-12-09 00:23 · ticket-reviewer · review 4: VERDICT PASS (docs/reviews/T-005-review-4.md)
- 2026-12-09 00:25 · ticket-reviewer · review 5: VERDICT PASS (docs/reviews/T-005-review-5.md)
- 2026-12-09 00:25 · owner · status in_review → done (detected)
- 2026-12-09 00:39 · owner · committed 912b665 "feat(core): add action registry, approval gate and mock executor"
