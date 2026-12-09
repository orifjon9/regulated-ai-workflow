# T-005 review 3
Build: succeeded, 0 warnings, 0 errors | Tests: 91 passed, 0 failed

Note: the ticket file still has AC3 unticked with its original wording and the status is changes_requested. Code and tests match what reviews 1 and 2 saw (same 91 tests).

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 high, no approvedBy → blocked_pending_approval | PASS | ApprovalGate.cs:29-30; `HighRisk_NoApprover_Blocked` asserts outcome, ApprovalRequired, VerifiedApprover null |
| AC2 bob approves alice → authorized | PASS | ApprovalGate.cs:47; `HighRisk_ValidApprover_Authorized` |
| AC3 `approvedBy: alice` by alice → approval_invalid / self_approval | FAIL | alice is an analyst, so ApprovalGate.cs:39-40 returns `approver_lacks_role` before the self check at :43. `AnalystApprovingSelf_LacksRole` pins that result. `SelfApproval_Invalid` proves self_approval only for bob→bob. The code follows SPEC §7 and core.md, but the literal criterion is unmet and the ticket is not amended. |
| AC4 frank / ghost → approver_not_found | PASS | `OtherTenantOrUnknownApprover_SameReason` compares the whole GateDecision for both cases; `Approver_LookupIsTenantScoped` is a positive control |
| AC5 carol → approver_lacks_role | PASS | `ViewerAsApprover_LacksRole` |
| AC6 viewer requester → denied_unauthorized / role_not_permitted | PASS | ApprovalGate.cs:21-22; `ViewerRequester_DeniedBeforeApproverChecks` gives a valid approver (bob) and still gets denied, VerifiedApprover null |
| AC7 low risk, analyst → authorized without approval | PASS | `LowRisk_AnalystNoApprover_AuthorizedWithoutApproval`; `LowRisk_BogusApprovedBy_IsIgnoredNotVerified` |
| AC8 unknown / wrong case → not found | PASS | `UnknownOrWrongCase_NotFound` (5 cases, includes `MarkVendorApproved`) |
| AC9 status changes only in request's tenant | PASS | `MarkVendorApproved_ChangesOnlyOwnTenant` checks tenant-a vendor-y and tenant-b vendor-x unchanged; `VendorOnlyInOtherTenant_ThrowsAndChangesNothing` |
| AC10 method names | PASS | `RequestOrVerifyApproval` and `ExecuteMockAction` exist and tests call them. The executor has an extra `verifiedApprover` parameter (see SHOULD). |

## Scope
- In scope: gate, registry, handler, executor, `CountingActionHandler`, `StatusReason` enum, DI registration (ServiceCollectionExtensions.cs).
- Out of scope not built: no audit or orchestrator wiring, no `exportPrivilegedSummary`. A registry test asserts it is absent.
- Deviation: `ExecuteMockAction` and `IActionHandler.HandleAsync` take `verifiedApprover`. The log records it, but the ticket text does not.
- The ticket asks for `ApprovalGateTests`, `ActionRegistryTests` and `ActionExecutorTests` as separate test classes. They are in one file, ActionTests.cs. This is fine.

## Invariants
- 1/7: the gate is deterministic. The approver lookup uses `request.TenantId` only. Unknown and other-tenant approvers get an identical decision. Results carry the verified approver, not the claim.
- 5: the handler updates by `request.TenantId`; tenant-b vendors stay unchanged in the tests.
- 10: registry, gate and executor are registered as singletons.
- 4: a missing vendor throws, so there is no silent success. T-008 must map this to `failed`.
- Audit and logging are not touched.

## Findings
- [MUST] docs/tickets/T-005-gate-and-rbac.md AC3 — the literal criterion (alice approves alice → self_approval) contradicts the fixed gate order in SPEC §7 and core.md. The code is correct per those. The owner must amend AC3 and tick it, or change the SPEC order. For example: "bob approving bob → self_approval; alice approving alice → approver_lacks_role per the SPEC §7 order". I did not change it.
- [SHOULD] docs/tickets/T-005-gate-and-rbac.md — record the `verifiedApprover` parameter on `ExecuteMockAction` and `IActionHandler`.
- [NIT] ActionExecutor.cs — nothing forces callers to hold an Authorized decision. T-008 needs a "handler not called" test for non-authorized outcomes.

VERDICT: FAIL
