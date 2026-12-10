---
id: T-007
title: Idempotent execution
status: draft
tier: stretch
depends_on: [T-008]
spec: ["Brief live follow-up: duplicate execution", "SPEC §8 Idempotency", "CLAUDE.md invariant 9"]
estimate: 15m
---
## Goal
Stretch 2. An authorized action executes at most once per key: reserve before execute, keyed by
`(tenantId, key)`, bound to a request fingerprint. (The brief only asks to *explain* this; building it makes the
live follow-up answer concrete.)

## In scope
- `IIdempotencyStore { TryReserve, Complete, Release }` → `Reserved | Replay(response) | InProgress | FingerprintMismatch`;
  `InMemoryIdempotencyStore` with atomic `ConcurrentDictionary.TryAdd`; key and fingerprint derivation per SPEC §8.
- Orchestrator wiring: reserve only after the gate authorizes; complete after success; release on handler failure;
  replay returns the stored response with `idempotentReplay: true` and writes `action.replayed`.
- API: in-progress → 409, fingerprint mismatch → 422.
- README "Scope and time" updated.

## Out of scope
- Expiry/TTL and shared storage (production notes only).

## Acceptance criteria
- [ ] AC1 — store: first reserve → `Reserved`; after `Complete`, same key + fingerprint → `Replay`.
- [ ] AC2 — store: same key, different fingerprint → `FingerprintMismatch`; reserved-not-completed → `InProgress`; after `Release` → `Reserved`.
- [ ] AC3 — store: 50 parallel `TryReserve` calls for one key → exactly one `Reserved`.
- [ ] AC4 — orchestrator: same request twice with the same key → handler runs once; second response `idempotentReplay: true`; `action.replayed` written.
- [ ] AC5 — orchestrator: blocked, then the same request with `approvedBy: bob` → executes (blocked result was not cached).
- [ ] AC6 — orchestrator: the same key used by tenant-b does not replay tenant-a's result.
- [ ] AC7 — API: key reused with a different body → 422.

## Tests
- `IdempotencyStoreTests` → AC1–AC3
- `IdempotencyFlowTests.SameKey_ExecutesOnce`, `BlockedThenApproved_Executes`, `KeyInOtherTenant_DoesNotReplay` → AC4–AC6
- `ApiTests.IdempotencyKeyReuse_422` → AC7

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 08:35 · owner · status approved → draft (detected)
- 2026-12-09 23:33 · owner · status approved → draft (detected)
