---
id: T-005
title: Action registry, approval gate, RBAC and mock execution
status: draft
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
- `ActionExecutor.ExecuteMockAction(action, request)` — calls the handler; no I/O.
- Test fake `CountingActionHandler`.

## Out of scope
- Wiring gate → audit → executor (T-008). `exportPrivilegedSummary`.

## Acceptance criteria
- [ ] AC1 — high risk, no `approvedBy` → `blocked_pending_approval`.
- [ ] AC2 — high risk, `approvedBy: bob` (tenant-a approver), requester alice → authorized.
- [ ] AC3 — `approvedBy: alice` by alice → `approval_invalid` / `self_approval`.
- [ ] AC4 — `approvedBy: frank` (tenant-b) and `approvedBy: ghost` (unknown) → both `approval_invalid` / `approver_not_found`.
- [ ] AC5 — `approvedBy: carol` (viewer) → `approval_invalid` / `approver_lacks_role`.
- [ ] AC6 — requester carol (viewer) with `approvedBy: bob` → `denied_unauthorized` / `role_not_permitted` (role checked first).
- [ ] AC7 — low risk, analyst, no approver → authorized without approval.
- [ ] AC8 — unknown action name (and different casing, `MarkVendorApproved`) → not found in the registry.
- [ ] AC9 — `ExecuteMockAction` with `markVendorApproved` changes vendor status only in the request's tenant.
- [ ] AC10 — public methods are named `RequestOrVerifyApproval` and `ExecuteMockAction` (match the brief).

## Tests
- `ApprovalGateTests` — one test per AC1–AC7 (AC4 as a theory)
- `ActionRegistryTests.UnknownOrWrongCase_NotFound` → AC8
- `ActionExecutorTests.MarkVendorApproved_ChangesOnlyOwnTenant` → AC9

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
