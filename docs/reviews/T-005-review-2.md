# T-005 review 2
Build: succeeded, 0 warnings, 0 errors | Tests: 91 passed, 0 failed

Note: the ticket file is unchanged since review 1 (AC3 wording and tick, ExecuteMockAction signature). Code and tests are unchanged too.

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 high, no approvedBy → blocked_pending_approval | PASS | ApprovalGate.cs:29-30; `HighRisk_NoApprover_Blocked` asserts outcome, ApprovalRequired, VerifiedApprover null |
| AC2 bob approves alice → authorized | PASS | ApprovalGate.cs:47; `HighRisk_ValidApprover_Authorized` |
| AC3 `approvedBy: alice` by alice → approval_invalid / self_approval | FAIL | alice is an analyst, so ApprovalGate.cs:39-40 returns `approver_lacks_role` before the self check at :43. `AnalystApprovingSelf_LacksRole` pins this. `SelfApproval_Invalid` proves self_approval only for bob→bob. The code matches SPEC §7 and core.md, but the literal criterion is unmet and the ticket is not amended. |
| AC4 frank / ghost → approver_not_found | PASS | `OtherTenantOrUnknownApprover_SameReason` compares the whole GateDecision for both cases; `Approver_LookupIsTenantScoped` is a positive control |
| AC5 carol → approver_lacks_role | PASS | `ViewerAsApprover_LacksRole` |
| AC6 viewer requester → denied_unauthorized / role_not_permitted | PASS | ApprovalGate.cs:21-22; `ViewerRequester_DeniedBeforeApproverChecks` supplies valid approver bob and still gets denied, VerifiedApprover null |
| AC7 low risk, analyst → authorized without approval | PASS | `LowRisk_AnalystNoApprover_AuthorizedWithoutApproval`; `LowRisk_BogusApprovedBy_IsIgnoredNotVerified` |
| AC8 unknown / wrong case → not found | PASS | `UnknownOrWrongCase_NotFound` (5 cases, includes `MarkVendorApproved`) |
| AC9 status changes only in request's tenant | PASS | `MarkVendorApproved_ChangesOnlyOwnTenant` checks tenant-a vendor-y and tenant-b vendor-x unchanged; `VendorOnlyInOtherTenant_ThrowsAndChangesNothing` |
| AC10 method names | PASS | `RequestOrVerifyApproval` and `ExecuteMockAction` exist and are called by tests. Executor has an extra `verifiedApprover` parameter (see SHOULD). |

## Scope
- In scope: gate, registry, handler, executor, `CountingActionHandler`, `StatusReason` enum, DI registration.
- Out of scope not built: no audit/orchestrator wiring, no `exportPrivilegedSummary` (registry test asserts it is absent).
- Deviation: `ExecuteMockAction` and `IActionHandler.HandleAsync` take `verifiedApprover`. This is logged but not reflected in the ticket text.

## Invariants
- 1/7: the gate is deterministic. The approver lookup uses `request.TenantId` only. Unknown and other-tenant approvers give the same reason. Results carry the verified approver, not the claim (`Executor_CallsHandlerOnceWithVerifiedApproverNotTheClaim`).
- 5: the handler updates by `request.TenantId`; tenant-b vendors are unchanged in tests.
- 10: gate, registry and executor are registered as singletons.
- 4: a missing vendor throws, so there is no silent success. T-008 must map this to `failed`.
- Audit and logging are not touched.

## Findings
- [MUST] docs/tickets/T-005-gate-and-rbac.md AC3 — the literal criterion (alice approves alice → self_approval) contradicts the fixed gate order. The code is correct per SPEC §7 and core.md. The owner must amend AC3 (for example: "bob approving bob → self_approval; alice→alice → approver_lacks_role per SPEC §7 order") and tick it, or change the SPEC order. I did not change it.
- [SHOULD] docs/tickets/T-005-gate-and-rbac.md — record the `verifiedApprover` parameter on `ExecuteMockAction` and `IActionHandler`.
- [NIT] ActionExecutor.cs — nothing forces callers to hold an Authorized decision. T-008 needs a "handler not called" test for non-authorized outcomes.

VERDICT: FAIL
