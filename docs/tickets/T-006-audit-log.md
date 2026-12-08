---
id: T-006
title: Append-only audit log
status: draft
tier: core
depends_on: [T-002]
spec: ["Brief: writeAuditEvent", "SPEC §8 Audit", "CLAUDE.md invariant 8"]
estimate: 5m
---
## Goal
`writeAuditEvent`: an append-only, per-tenant log that holds IDs, codes and hashes only.

## In scope
- `AuditEvent` record with the fields in SPEC §8 (without `PreviousHash`/`Hash`; those come with T-015).
- `IAuditLog { WriteAuditEvent(event), Query(tenantId) }`; `InMemoryAuditLog` (thread-safe, per-tenant sequence),
  timestamps from `TimeProvider`.
- Helpers for `QuestionHash` (SHA-256) and `IdempotencyKeyHash`.
- Test fake `ThrowingAuditLog`.

## Out of scope
- Which events to write and when (T-008). Hash chain and audit endpoint (T-015, stretch). Persistence.

## Acceptance criteria
- [ ] AC1 — `Query("tenant-a")` returns only tenant-a events, in sequence order.
- [ ] AC2 — the `AuditEvent` type has no field that can hold question text or document text (only hashes, IDs, codes).
- [ ] AC3 — timestamps come from the injected `TimeProvider`.
- [ ] AC4 — 100 parallel writes produce 100 events with unique, gap-free sequence numbers per tenant.
- [ ] AC5 — there is no update or delete method (append-only by construction).
- [ ] AC6 — the write method is named `WriteAuditEvent` (matches the brief).

## Tests
- `AuditLogTests.Query_IsTenantScoped` → AC1
- `AuditLogTests.UsesTimeProvider` → AC3
- `AuditLogTests.ParallelWrites_UniqueSequence` → AC4
- AC2, AC5 by inspecting the types (noted in the log).

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
