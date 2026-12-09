# T-005 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 91 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 high, no approvedBy → blocked | PASS | ApprovalGate.cs step 3; `HighRisk_NoApprover_Blocked` asserts outcome, ApprovalRequired, VerifiedApprover null |
| AC2 bob approves alice → authorized | PASS | `HighRisk_ValidApprover_Authorized` (Authorized, Reason null, VerifiedApprover "bob") |
| AC3 `approvedBy: alice` by alice → approval_invalid / self_approval | FAIL | Literal wording not met: alice is an analyst, so ApprovalGate.cs step 5 returns `approver_lacks_role` (pinned by `AnalystApprovingSelf_LacksRole`). `SelfApproval_Invalid` proves self_approval only with bob→bob. Code follows SPEC §7 order (role before self) and the implementer flagged it, but the ticket is unamended and AC3 is unticked. |
| AC4 frank / ghost → approver_not_found | PASS | `OtherTenantOrUnknownApprover_SameReason` compares the full GateDecision for both cases; `Approver_LookupIsTenantScoped` adds a positive control |
| AC5 carol → approver_lacks_role | PASS | `ViewerAsApprover_LacksRole` |
| AC6 viewer requester → denied / role_not_permitted first | PASS | `ViewerRequester_DeniedBeforeApproverChecks` (valid approver bob supplied, still denied, VerifiedApprover null) |
| AC7 low risk, analyst → authorized w/o approval | PASS | `LowRisk_AnalystNoApprover_AuthorizedWithoutApproval`; bogus approvedBy ignored test too |
| AC8 unknown / wrong-case name not found | PASS | ActionRegistry.cs uses `StringComparer.Ordinal`; `UnknownOrWrongCase_NotFound` (5 cases) |
| AC9 status changes only in request's tenant | PASS | `MarkVendorApproved_ChangesOnlyOwnTenant` checks tenant-a vendor-y and tenant-b vendor-x unchanged; `VendorOnlyInOtherTenant_ThrowsAndChangesNothing` |
| AC10 method names | PASS (with note) | `RequestOrVerifyApproval`, `ExecuteMockAction` exist. Executor takes an extra `verifiedApprover` parameter versus the ticket's `(action, request)` (see SHOULD). |

## Scope
- No wiring to audit/orchestrator, no `exportPrivilegedSummary` (registry test asserts it is absent). In scope.
- Extra: `StatusReason` enum in Enums.cs, DI registration, extra tests. Reasonable; logged as deviations.
- `ExecuteMockAction` / `IActionHandler` signature widened with `verifiedApprover`. Logged, but differs from the ticket text.

## Invariants
- 1/7: Gate is deterministic code; approver looked up with `request.TenantId` only; unknown and other-tenant give the same reason; handler result echoes the verified approver, not the claim (`Executor_CallsHandlerOnceWithVerifiedApproverNotTheClaim`).
- 5: handler uses `TryUpdateStatus(request.TenantId, ...)`; tenant-b vendor untouched in tests.
- 10: Registry, gate, executor registered with AddSingleton.
- 4: Missing vendor throws (T-008 maps to failed); not executed silently.
- Audit/logging not touched.

## Findings
- [MUST] docs/tickets/T-005-gate-and-rbac.md AC3 — literal criterion unmet by design. The code is right per SPEC §7. Owner must amend AC3 to "bob approving bob → self_approval (alice→alice → approver_lacks_role per SPEC §7 order)" and tick it, or change the code/SPEC. I did not change it.
- [SHOULD] ActionExecutor.cs:8 — signature differs from ticket text `ExecuteMockAction(action, request)`; amend the ticket text to record the `verifiedApprover` parameter.
- [NIT] ActionExecutor.cs — nothing enforces that callers hold an Authorized GateDecision; acceptable until T-008 wiring, which must be tested for "handler not called" on non-authorized outcomes.

VERDICT: FAIL
