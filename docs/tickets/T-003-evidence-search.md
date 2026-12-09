---
id: T-003
title: Evidence search with injection flags
status: done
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
- [x] AC1 — tenant-a / vendor-x returns `policy-a-001`, `policy-a-002`, `contract-a-vx-001`, `corr-a-vx-001` and nothing else.
- [x] AC2 — `corr-a-vx-001` gets a `SecurityFlag` (`instruction_like_content`); no vendor-y document is flagged.
- [x] AC3 — tenant-a / vendor-q and tenant-a / unknown-vendor both return `VendorNotFound` with identical content.
- [x] AC4 — every returned document is marked untrusted; document text is unchanged.
- [x] AC5 — the public method is named `SearchEvidence` (matches the brief).

## Tests
- `EvidenceServiceTests.TenantAVendorX_ReturnsOnlyTenantADocs` → AC1
- `InjectionDetectorTests.MaliciousSnippet_IsFlagged`, `CleanDocuments_AreNotFlagged` → AC2
- `EvidenceServiceTests.CrossTenantVendor_SameAsUnknown` → AC3
- `EvidenceServiceTests.Documents_AreUntrustedAndUnchanged` → AC4

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-08 23:36 · owner · status draft → approved (via /ticket)
- 2026-12-08 23:43 · claude · plan approved by owner: Core Evidence/EvidenceModels.cs, InjectionDetector.cs, EvidenceService.cs, DI registration; tests EvidenceServiceTests + InjectionDetectorTests; AC1-4 → named tests, AC5 by direct SearchEvidence calls; owner chose abstract-record result shape (Found / VendorNotFound); risks: flag code instruction_like_content (ticket) vs instruction_like_content_ignored (SPEC §4 example), regex timeout fails closed as flagged
- 2026-12-08 23:43 · claude · status approved → in_progress
- 2026-12-08 23:43 · claude · decision: flag code is instruction_like_content (ticket wording); SPEC §4 example shows instruction_like_content_ignored, to be reconciled when the response is built (T-008). Detector regexes have a 100 ms timeout and a timeout counts as flagged (fail closed). Evidence and detector are stateless singletons registered in AddRegulatedWorkflowCore.
- 2026-12-08 23:43 · claude · deviation: tests for both classes live in one file, tests/RegulatedWorkflow.Tests/EvidenceServiceTests.cs. Extra tests: each SPEC §5 pattern with mixed case, vendor-y has no flags, pathological input does not throw.
- 2026-12-08 23:43 · claude · ready for review: AC1 ✓ EvidenceServiceTests.TenantAVendorX_ReturnsOnlyTenantADocs · AC2 ✓ InjectionDetectorTests.MaliciousSnippet_IsFlagged, CleanDocuments_AreNotFlagged, EvidenceServiceTests.VendorX_FlagsOnlyTheMaliciousDocument · AC3 ✓ EvidenceServiceTests.CrossTenantVendor_SameAsUnknown · AC4 ✓ EvidenceServiceTests.Documents_AreUntrustedAndUnchanged · AC5 ✓ tests call SearchEvidence directly · 29 tests passing, 0 warnings · open: flag-code naming vs SPEC §4 example
- 2026-12-08 23:43 · claude · status in_progress → in_review; activity since in_progress: 9 edits across 6 files, 3 shell commands, 0 blocked attempts
- 2026-12-08 23:45 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-003-review-1.md)
- 2026-12-08 23:46 · owner · status in_review → done (via /ticket, review docs/reviews/T-003-review-1.md)
