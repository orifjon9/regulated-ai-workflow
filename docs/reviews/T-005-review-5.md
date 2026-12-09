# T-005 review 5
Build: succeeded, 0 warnings, 0 errors | Tests: 91 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 | PASS | ApprovalGate.cs:29-30; `ApprovalGateTests.HighRisk_NoApprover_Blocked` asserts BlockedPendingApproval, ApprovalRequired, VerifiedApprover null |
| AC2 | PASS | ApprovalGate.cs:47; `HighRisk_ValidApprover_Authorized` (alice requests, bob approves) asserts Authorized, no reason, VerifiedApprover "bob" |
| AC3 | PASS | Amended wording and the SPEC §7 order are both honoured (role check at :39, self check at :43). `SelfApproval_Invalid` (bob to bob) gives self_approval. `AnalystApprovingSelf_LacksRole` (alice to alice) gives approver_lacks_role. |
| AC4 | PASS | ApprovalGate.cs:34-36 looks the approver up with the request's tenant. `OtherTenantOrUnknownApprover_SameReason` (frank, ghost) asserts identical decisions. `Approver_LookupIsTenantScoped` adds a positive and a negative case. |
| AC5 | PASS | `ViewerAsApprover_LacksRole` (carol) |
| AC6 | PASS | ApprovalGate.cs:21 runs the RBAC check first. `ViewerRequester_DeniedBeforeApproverChecks` asserts DeniedUnauthorized and RoleNotPermitted. |
| AC7 | PASS | `LowRisk_AnalystNoApprover_AuthorizedWithoutApproval`. `LowRisk_BogusApprovedBy_IsIgnoredNotVerified` shows the claim is ignored. |
| AC8 | PASS | ActionRegistry.cs uses an Ordinal comparer. `UnknownOrWrongCase_NotFound` has 5 cases, including `MarkVendorApproved`. |
| AC9 | PASS | MarkVendorApprovedHandler.cs:12 uses `request.TenantId`. `MarkVendorApproved_ChangesOnlyOwnTenant` asserts tenant-a vendor-x is Approved while tenant-a vendor-y and tenant-b vendor-x are unchanged. `VendorOnlyInOtherTenant_ThrowsAndChangesNothing` covers the cross-tenant case. |
| AC10 | PASS | The methods `RequestOrVerifyApproval` and `ExecuteMockAction` exist and the tests call them. |

## Scope
- In scope: Actions/*, StatusReason enum, DI registration, ActionTests.cs.
- Deviation: the tests and `CountingActionHandler` live in ActionTests.cs. This is logged and harmless.
- Out of scope: not built. The gate-to-audit-to-executor wiring and `exportPrivilegedSummary` are absent. A test confirms the registry has only `markVendorApproved`.

## Invariants
- 1 and 7: the gate is deterministic code. The approver is looked up in the same tenant. Unknown and other-tenant approvers share one reason. The role check comes before the self check, as SPEC §7 orders them.
- 5: the lookup and the vendor update both use `request.TenantId`.
- 4: an unknown action is not found in the registry. This ticket's handler throws when the vendor is missing, and T-008 must map that to `failed`.
- 11: a vendor that exists only in another tenant throws the same way as a vendor that does not exist.
- 8, 9 and 10 belong to T-008. Nothing in this diff contradicts them.

## Findings
- [NIT] ActionExecutor.cs:7 — the executor does not require an Authorized decision. This is by design and is deferred to T-008. T-008 must test that the handler is not called for blocked, denied or invalid outcomes, and that the audit append precedes execution.

VERDICT: PASS
