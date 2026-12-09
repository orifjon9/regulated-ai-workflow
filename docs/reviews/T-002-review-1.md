# T-002 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 12 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 seed matches SPEC §3 | PASS | `SeedData.cs` compared row by row with SPEC §3: 2 tenants, 6 users with the listed roles, 4 vendors (payment_data, pending_review), 12 documents with matching IDs, kinds, sources, tags and text. `SeedDataTests.Seed_MatchesSpecCounts` asserts 7/5 documents, 6 users and each role, and unique document IDs. |
| AC2 tenant-a never sees tenant-b docs | PASS | `InMemoryStores.cs:48-50` applies `TenantId == tenantId` first. `EvidenceStoreTests.TenantA_NeverReturnsTenantBDocuments` runs for vendor-x, vendor-y, vendor-q and unknown. It asserts every result has TenantId tenant-a. `VendorX_ReturnsTenantPoliciesPlusOwnDocuments` asserts the exact ID set. |
| AC3 cross-tenant vendor equals unknown | PASS | `VendorStoreTests.CrossTenantVendor_IsIndistinguishableFromUnknown` asserts `Find("tenant-a","vendor-q")` is null, as is an unknown ID. It also asserts that `TryUpdateStatus` returns false and that the tenant-b vendor is unchanged. |
| AC4 frank not found in tenant-a | PASS | `DirectoryStoreTests.UserFromOtherTenant_NotFound` asserts null for tenant-a and found for tenant-b. |
| AC5 no ID-only read | PASS | `Stores/Interfaces.cs`: all 4 methods take `tenantId` first. There is no ID-only method. |
| AC6 singletons | PASS | `ServiceCollectionExtensions.cs:12-14` uses `AddSingleton`. `ServiceRegistrationTests.Stores_AreSingletons` checks the descriptor lifetimes and that two resolutions return the same instance. |

## Scope
- In scope and present: enums, records, 3 store interfaces with in-memory implementations, SeedData, `AddRegulatedWorkflowCore`, and `CoreJson` (a small helper for snake_case enums, no logic).
- Extra enum `VendorStatus` is needed by `Vendor.Status` and is acceptable.
- Out-of-scope items (search logic, risk, gate, audit, orchestrator) were not built.
- Deviation: the 5 test classes are in one file instead of 5. Class and method names match the ticket. This is logged and harmless.
- `Core.csproj` now references `Microsoft.Extensions.DependencyInjection.Abstractions`. It is on the hook allow-list and has no ASP.NET dependency.

## Invariants
- 5 (tenant isolation): PASS. Every method takes `tenantId` and filters by it.
- 10 (thread-safe singletons): PASS. The vendor store uses a ConcurrentDictionary with a CAS update. The directory and evidence stores are immutable after construction. Registered as singletons.
- 11 (no existence oracle): PASS at store level. Other-tenant and unknown vendors both return null.
- 2 (rules read metadata only): the records carry Kind, Tags and DataCategories. No logic reads Text.

## Findings
- [SHOULD] `docs/DECISIONS.md` — the log says a DECISIONS entry is required for the new package, and none exists. Only the owner can edit that file, so the owner should add it. This is not a code defect.
- [NIT] `src/RegulatedWorkflow.Core/Stores/InMemoryStores.cs:8` — the directory store uses a plain `Dictionary`. It is safe because it is read-only, and the comment says so.
- [NIT] `tests/RegulatedWorkflow.Tests/StoreTests.cs:46` — `DocumentId.Contains("-b-")` is a weak proxy. The TenantId assertion on the previous line is the real check, so this does no harm.

No MUST findings.

VERDICT: PASS
