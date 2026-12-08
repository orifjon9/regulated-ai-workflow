---
id: T-003
title: Evidence search with injection flags
status: draft
tier: core
depends_on: [T-002]
spec: ["Brief: searchEvidence", "SPEC §5", "CLAUDE.md invariants 2, 5, 11"]
estimate: 5m
---
## Goal
`searchEvidence`: this tenant's policies plus this vendor's documents, each marked untrusted, with
instruction-like text flagged, never acted on.

## In scope
- `EvidenceService.SearchEvidence(tenantId, vendorId)` → `EvidenceResult` (documents + `SecurityFlag`s) or `VendorNotFound`.
- `InjectionDetector` with the case-insensitive patterns in SPEC §5. Flags only; never removes or rewrites text.

## Out of scope
- Risk escalation from flags (T-004). Any network or vector search.

## Acceptance criteria
- [ ] AC1 — tenant-a / vendor-x returns `policy-a-001`, `policy-a-002`, `contract-a-vx-001`, `corr-a-vx-001` and nothing else.
- [ ] AC2 — `corr-a-vx-001` gets a `SecurityFlag` (`instruction_like_content`); no vendor-y document is flagged.
- [ ] AC3 — tenant-a / vendor-q and tenant-a / unknown-vendor both return `VendorNotFound` with identical content.
- [ ] AC4 — every returned document is marked untrusted; document text is unchanged.
- [ ] AC5 — the public method is named `SearchEvidence` (matches the brief).

## Tests
- `EvidenceServiceTests.TenantAVendorX_ReturnsOnlyTenantADocs` → AC1
- `InjectionDetectorTests.MaliciousSnippet_IsFlagged`, `CleanDocuments_AreNotFlagged` → AC2
- `EvidenceServiceTests.CrossTenantVendor_SameAsUnknown` → AC3
- `EvidenceServiceTests.Documents_AreUntrustedAndUnchanged` → AC4

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
