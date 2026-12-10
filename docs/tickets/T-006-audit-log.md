---
id: T-006
title: Append-only audit log
status: done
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
- [x] AC1 — `Query("tenant-a")` returns only tenant-a events, in sequence order.
- [x] AC2 — the `AuditEvent` type has no field that can hold question text or document text (only hashes, IDs, codes).
- [x] AC3 — timestamps come from the injected `TimeProvider`.
- [x] AC4 — 100 parallel writes produce 100 events with unique, gap-free sequence numbers per tenant.
- [x] AC5 — there is no update or delete method (append-only by construction).
- [x] AC6 — the write method is named `WriteAuditEvent` (matches the brief).

## Tests
- `AuditLogTests.Query_IsTenantScoped` → AC1
- `AuditLogTests.UsesTimeProvider` → AC3
- `AuditLogTests.ParallelWrites_UniqueSequence` → AC4
- AC2, AC5 by inspecting the types (noted in the log).

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 00:43 · owner · status draft → approved (detected)
- 2026-12-09 00:45 · claude · plan approved by owner: Core Audit/AuditEvent.cs (+NewAuditEvent), IAuditLog.cs, InMemoryAuditLog.cs, AuditHashes.cs, DI registration (TimeProvider.System + singleton IAuditLog); tests AuditTests.cs incl. ThrowingAuditLog; AC1,3,4 → named tests, AC2 and AC5 by shape/surface reflection tests plus inspection, AC6 by direct calls; owner accepted async interface; risks: caller supplies NewAuditEvent and log stamps EventId/Sequence/Timestamp, no content validation at write (ApprovedBy is a claim), Outcome is a string until T-008, Guid.NewGuid for EventId may hit the purity hook
- 2026-12-09 00:45 · claude · status approved → in_progress
- 2026-12-09 00:46 · claude · AC2 and AC5 inspection: AuditEvent/NewAuditEvent hold only string IDs, hashes and codes, enums (Type, Role, RiskLevel), long Sequence, DateTimeOffset Timestamp and IReadOnlyList<string> codes/doc IDs; no field for question, snippet or document text. IAuditLog and InMemoryAuditLog expose only WriteAuditEvent and Query. Both are also pinned by reflection tests (an added field or method fails them).
- 2026-12-09 00:46 · claude · decision: WriteAuditEvent takes NewAuditEvent and returns the stored AuditEvent (EventId from Guid.NewGuid, Sequence and Timestamp assigned under the lock). Lists are copied on write and Query returns a snapshot, so stored events cannot be changed from outside. Both methods are async with a CancellationToken; a cancelled token writes nothing. No content validation at write (ApprovedBy is a claim). Outcome is a plain string until T-008 fixes its values. TimeProvider.System is registered with TryAddSingleton. The purity hook did not block Guid.NewGuid.
- 2026-12-09 00:46 · claude · deviation: all tests in tests/RegulatedWorkflow.Tests/AuditTests.cs (4 classes, ThrowingAuditLog there). Extra tests: stored event not changeable via caller lists, snapshot query, assigned ids on the returned event, cancelled token, singleton registration, field-type allow-list, hash vector and no-input-in-hash.
- 2026-12-09 00:46 · claude · ready for review: AC1 ✓ AuditLogTests.Query_IsTenantScoped · AC2 ✓ AuditEventTests.Shape_HasNoTextFields, FieldTypes_AreEnumsIdsAndLists + inspection · AC3 ✓ AuditLogTests.UsesTimeProvider · AC4 ✓ AuditLogTests.ParallelWrites_UniqueSequence (100 + 50 concurrent) · AC5 ✓ AuditLogTests.NoUpdateOrDelete_ByConstruction, StoredEvent_CannotBeChangedThroughCallerLists · AC6 ✓ tests call WriteAuditEvent · 105 tests passing, 0 warnings · open: T-008 must pass only IDs, codes and hashes and treat a throw as do-not-execute
- 2026-12-09 00:46 · claude · status in_progress → in_review; activity since in_progress: 10 edits across 7 files, 3 shell commands, 0 blocked attempts
- 2026-12-09 00:54 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-006-review-1.md)
- 2026-12-09 08:23 · owner · status in_review → done (detected)
- 2026-12-09 08:33 · owner · committed c553dd7 "feat(core): add append-only per-tenant audit log""
