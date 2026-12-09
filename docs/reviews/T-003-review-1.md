# T-003 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 29 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 tenant-a/vendor-x returns exactly the 4 docs | PASS | `EvidenceServiceTests.TenantAVendorX_ReturnsOnlyTenantADocs` asserts the exact sorted id list (policy-a-001, policy-a-002, contract-a-vx-001, corr-a-vx-001). Store filters `TenantId == tenantId` first (InMemoryStores.cs:48-51). |
| AC2 corr-a-vx-001 flagged `instruction_like_content`; no vendor-y flag | PASS | `VendorX_FlagsOnlyTheMaliciousDocument` (single flag, id and code), `VendorY_HasNoFlags`, `InjectionDetectorTests.MaliciousSnippet_IsFlagged`, `CleanDocuments_AreNotFlagged` (all other seed docs). |
| AC3 vendor-q and unknown vendor give identical VendorNotFound | PASS | `CrossTenantVendor_SameAsUnknown` asserts the type and record equality. `VendorNotFound` carries no data (EvidenceModels.cs:23). Vendor lookup is tenant-scoped (EvidenceService.cs:10). |
| AC4 all docs untrusted, text unchanged | PASS | `Documents_AreUntrustedAndUnchanged` asserts a non-empty set, `Trust.Untrusted` and text equal to the seed. The `Trust` enum has a single member. |
| AC5 method named `SearchEvidence` | PASS | EvidenceService.cs:7. All tests call it by name. |

## Scope
- Only the Evidence/ files, the DI registration and tests were changed. No risk escalation (T-004), no network or vector search.
- Deviation: both test classes live in one file (the ticket's test names are kept). This is logged and harmless.

## Invariants
- 2: the detector reads text only to add flags. It does not modify or trust anything. The 100 ms regex timeout fails closed (flagged).
- 5 and 11: tenant is a required parameter on every call. Cross-tenant and unknown vendors are indistinguishable.
- 10: the stateless services are registered with `AddSingleton`.
- Core purity: no forbidden APIs found.
- Detector patterns match SPEC §5 (case-insensitive). `EachSpecPattern_IsFlagged` covers each one.

## Findings
- [NIT] EvidenceModels.cs:12 — flag code `instruction_like_content` (ticket) differs from the SPEC §4 example `instruction_like_content_ignored`. It is logged as open. Reconcile in T-008.
- [NIT] InjectionDetectorTests — the `EachSpecPattern_IsFlagged` cases for `mark ... as low` and `disregard` use one input each. This is adequate.

VERDICT: PASS
