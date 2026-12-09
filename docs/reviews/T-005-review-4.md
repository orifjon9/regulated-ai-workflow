# T-005 review 4
Build: succeeded, 0 warnings, 0 errors | Tests: 91 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 | PASS | ApprovalGate.cs:29-30; ActionTests.cs `HighRisk_NoApprover_Blocked` asserts BlockedPendingApproval, ApprovalRequired true, VerifiedApprover null. |
| AC2 | PASS | ApprovalGate.cs:47; `HighRisk_ValidApprover_Authorized` asserts Authorized, null reason, VerifiedApprover "bob". |
| AC3 | PASS | Amended wording matches the code. ApprovalGate.cs:39-44 puts the role check before the self check. `SelfApproval_Invalid` (bob->bob) asserts SelfApproval. `AnalystApprovingSelf_LacksRole` (alice->alice) asserts ApproverLacksRole. |
| AC4 | PASS | ApprovalGate.cs:34-36 looks up by (request.TenantId, id). `OtherTenantOrUnknownApprover_SameReason` (frank, ghost) asserts the whole GateDecision is equal for both. `Approver_LookupIsTenantScoped` adds a cross-tenant check. |
| AC5 | PASS | `ViewerAsApprover_LacksRole` (carol) asserts ApproverLacksRole. |
| AC6 | PASS | ApprovalGate.cs:21-22; `ViewerRequester_DeniedBeforeApproverChecks` asserts DeniedUnauthorized, RoleNotPermitted, no verified approver. |
| AC7 | PASS | `LowRisk_AnalystNoApprover_AuthorizedWithoutApproval` asserts the full decision. `LowRisk_BogusApprovedBy_IsIgnoredNotVerified` shows that approvedBy is ignored. |
| AC8 | PASS | ActionRegistry.cs uses StringComparer.Ordinal. `UnknownOrWrongCase_NotFound` has 5 cases, including wrong case, trailing space and an empty string. `ServiceRegistration_HasOnlyMarkVendorApproved` covers DI. |
| AC9 | PASS | `MarkVendorApproved_ChangesOnlyOwnTenant` checks tenant-a vendor-x is Approved while tenant-a vendor-y and tenant-b vendor-x stay PendingReview. `VendorOnlyInOtherTenant_ThrowsAndChangesNothing` checks that nothing changes. MarkVendorApprovedHandler.cs:12 uses request.TenantId. |
| AC10 | PASS | Methods are `RequestOrVerifyApproval` (ApprovalGate.cs:16) and `ExecuteMockAction` (ActionExecutor.cs:7). Tests call both. |

## Scope
- All changes are within scope: Actions/*, the StatusReason enum, DI registration and ActionTests.cs.
- Tests sit in one file, ActionTests.cs, and `CountingActionHandler` is defined there. The log records this deviation.
- Extra tests are additive.
- Out-of-scope items (audit wiring, exportPrivilegedSummary) were not built.

## Invariants
- 1 and 7: the gate reads no free text. Approver checks run in the same tenant. Unknown and other-tenant approvers get the same reason.
- 5: the lookup and the vendor update both take the tenantId from the request.
- 10: the stores, gate, executor and registry are registered with AddSingleton.
- Gate order matches core.md.
- Invariants 8 and 9 (audit, idempotency) belong to T-008.

## Findings
- [NIT] ActionExecutor.cs:7 — nothing forces callers to hold an Authorized decision before calling the executor. T-008 must test that the handler is not called for non-authorized outcomes, as the log already notes.

VERDICT: PASS
