---
id: T-015
title: Audit hash chain and audit endpoint
status: done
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
- [x] AC1 — `VerifyChain` is true for an untouched log and false after any field of any event is changed.
- [x] AC2 — chains are per tenant: tenant-b writes don't affect tenant-a's chain.
- [x] AC3 — 100 parallel writes keep a valid chain.
- [x] AC4 — `GET /api/audit` as alice → 403; as dana → 200 with tenant-a events only and `chainValid: true`.

## Tests
- `AuditChainTests.Tampering_BreaksChain`, `ChainsArePerTenant`, `ParallelWrites_ChainStaysValid` → AC1–AC3
- `ApiTests.Audit_AuditorOnly_TenantScoped` → AC4

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 23:33 · owner · status draft → approved (detected)
- 2026-12-09 23:35 · claude · plan approved by owner: Core/Audit (AuditEvent + PreviousHash/Hash, new AuditChain, InMemoryAuditLog, IAuditLog.VerifyChain, new AuditReader with the auditor check in Core), ServiceCollectionExtensions, Api GET /api/audit, requests.http scenarios 16-17, README and DEVELOPER_GUIDE; AC1 → AuditChainTests.Tampering_BreaksChain, AC2 → ChainsArePerTenant, AC3 → ParallelWrites_ChainStaysValid, AC4 → ApiTests.Audit_AuditorOnly_TenantScoped; owner-approved test edits: AuditTests.NoUpdateOrDelete_ByConstruction expected list gains VerifyChain, and the two IAuditLog test fakes get a VerifyChain member; risks: tail truncation is not detectable by the chain, endpoint exposes plain SHA-256 question and key hashes, DEMO.md untouched until the owner supplies captured responses for 16-17
- 2026-12-09 23:35 · claude · status approved → in_progress
- 2026-12-09 23:37 · claude · decision: the chain hashes the event with plain Web JSON options, not CoreJson.Options. First attempt used CoreJson.Options and the existing OrchestratorTests.InvalidQuestionActionOrRole_Rejected failed, because the strict enum converter throws on an undefined Role (Role)99 and the audit write then failed the run. Fixed in Core; the test is unchanged and passes
- 2026-12-09 23:37 · claude · stopped for the owner: two existing tests assert the pre-T-015 state and now fail: AuditEventTests.Shape_HasNoTextFields (its list of log-assigned fields lacks PreviousHash and Hash) and ApiTests.OtherRoutes_DoNotExist (asserts GET /api/audit is 404). Neither edit was in the approved plan, so I have not changed them. Everything else passes
- 2026-12-09 23:37 · hook · end-of-turn check failed: `dotnet test` — [xUnit.net 00:00:02.29] RegulatedWorkflow.Tests.ApiTests.OtherRoutes_DoNotExist [FAIL]
- 2026-12-09 23:38 · hook · blocked claude (guard-bash): Do not write files through the shell (>, >>, tee, sed -i). Use the Edit or Write tool so the ticket and write guards apply.
- 2026-12-09 23:38 · claude · owner approved the two extra test edits: AuditEventTests.Shape_HasNoTextFields (log-assigned list gains PreviousHash and Hash) and ApiTests.OtherRoutes_DoNotExist (404 check moved from /api/audit to /api/unknown). Purpose of both tests unchanged; the 405 check and the no-text-field check stay. One blocked attempt: a stray no-op `sed -i` in a shell command (mine, pointless), rerun without it
- 2026-12-09 23:38 · claude · ready for review: AC1 ✓ AuditChainTests.Tampering_BreaksChain (19 field edits) + Tampering_FirstAndLastEvent, RemovedOrReorderedEvents, UntouchedLog_VerifiesTrue · AC2 ✓ ChainsArePerTenant · AC3 ✓ ParallelWrites_ChainStaysValid (100 writes, two tenants) · AC4 ✓ ApiTests.Audit_AuditorOnly_TenantScoped (alice 403, dana 200, 3 tenant-a events, chainValid true, no tenant-b) + Audit_MissingOrBadIdentity_401 + Reader_* · 246 tests passing, 0 warnings · open: tail truncation is undetectable by design (README states it); endpoint returns plain SHA-256 question and key hashes as stored; DEMO.md has no captured responses for scenarios 16-17 yet; CLI demo does not print chain status
- 2026-12-09 23:38 · claude · status in_progress → in_review; activity since in_progress: 32 edits across 15 files, 8 shell commands, 1 blocked attempts
- 2026-12-09 23:39 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-015-review-1.md)
- 2026-12-09 23:43 · owner · status in_review → done (detected)
- 2026-12-09 23:45 · owner · committed 6d7154d "feat(audit): add per-tenant hash chain and auditor-only audit endpoint"
