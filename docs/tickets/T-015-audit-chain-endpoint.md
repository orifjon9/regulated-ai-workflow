---
id: T-015
title: Audit hash chain and audit endpoint
status: draft
tier: stretch
depends_on: [T-006, T-009]
spec: ["SPEC §8 Audit (hash chain)", "SPEC §4 GET /api/audit", "CLAUDE.md invariant 8"]
estimate: 10m
---
## Goal
Stretch 3. Tamper-evident audit (per-tenant hash chain) and an auditor-only endpoint to read it.

## In scope
- `PreviousHash` and `Hash` on `AuditEvent`; `Hash = SHA256(PreviousHash + canonical JSON without Hash)`.
- `IAuditLog.VerifyChain(tenantId)`.
- `GET /api/audit` — auditor only (else 403); this tenant's events + `chainValid`.
- `requests.http` and README updated (scenario 11).

## Out of scope
- Persistent or WORM storage (production notes only).

## Acceptance criteria
- [ ] AC1 — `VerifyChain` is true for an untouched log and false after any field of any event is changed.
- [ ] AC2 — chains are per tenant: tenant-b writes don't affect tenant-a's chain.
- [ ] AC3 — 100 parallel writes keep a valid chain.
- [ ] AC4 — `GET /api/audit` as alice → 403; as dana → 200 with tenant-a events only and `chainValid: true`.

## Tests
- `AuditChainTests.Tampering_BreaksChain`, `ChainsArePerTenant`, `ParallelWrites_ChainStaysValid` → AC1–AC3
- `ApiTests.Audit_AuditorOnly_TenantScoped` → AC4

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
