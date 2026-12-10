# T-015 review 1
Build: pass, 0 warnings | Tests: 246 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 VerifyChain true untouched, false after any field changed | PASS | `AuditChain.cs:24-46` hashes the whole serialized event minus `hash` and checks Sequence, TenantId, PreviousHash and Hash. `AuditChainTests.Tampering_BreaksChain` is a theory with 19 edits (every AuditEvent field) on the middle event, asserting `Verify` is true first and false after. `UntouchedLog_VerifiesTrue`, `Tampering_FirstAndLastEvent`, `RemovedOrReorderedEvents` also pass. Tampering is simulated on copies passed to the same verifier `InMemoryAuditLog.VerifyChain` uses (`InMemoryAuditLog.cs:35-36`), which is reasonable because stored events are immutable. |
| AC2 chains per tenant | PASS | `InMemoryAuditLog.cs:17-18` takes the previous hash from the same tenant's list only. `ChainsArePerTenant` asserts tenant-a's events are unchanged after tenant-b writes, tenant-b starts at Genesis, and both verify. |
| AC3 100 parallel writes keep a valid chain | PASS | Hash is assigned inside the existing lock (`InMemoryAuditLog.cs:14-30`). `ParallelWrites_ChainStaysValid` runs 100 `Task.Run` writes across two tenants, checks the count is 50 and both chains verify. |
| AC4 GET /api/audit: alice 403, dana 200 with tenant-a only and chainValid true | PASS | `WorkflowEndpoints.cs:16-27` uses identity from headers only and calls `AuditReader`. The auditor check is in Core (`AuditReader.cs:20`). `ApiTests.Audit_AuditorOnly_TenantScoped` asserts 403 for alice, 200 for dana, `chainValid` true, 3 events all tenant-a, and event IDs equal to tenant-a's store. Tenant-b had a run in that test, so the tenant-only assertion is meaningful. Extra tests: `Audit_MissingOrBadIdentity_401` and `Reader_NonAuditor_IsDenied` for analyst, approver and viewer. |

## Scope
- In scope and present: AuditEvent hash fields, `AuditChain`, `IAuditLog.VerifyChain`, `AuditReader`, the endpoint, scenarios 16-17 in `requests.http`, and README/DEVELOPER_GUIDE edits (not read in detail).
- Existing tests edited, with owner approval recorded in the ticket log: `AuditTests` (method list gains VerifyChain, stamped-field list gains PreviousHash and Hash), `ApiTests.OtherRoutes_DoNotExist` (404 probe moved to /api/unknown), and the two IAuditLog fakes. The purpose of each test is unchanged and I saw no weakening.
- The working tree also modifies `T-007` and `T-010` ticket files and `README.md`. These are unrelated to T-015 and I did not review them. The owner should check they are intentional before committing.
- Nothing from "Out of scope" was built.

## Invariants
- 5 Tenant isolation: the reader takes only the caller's tenant, with no parameter to read another tenant. PASS.
- 8 Audit and safe logging: the endpoint returns stored events, which contain IDs, codes and hashes only. `AuditEventTests.Shape_HasNoTextFields` still guards this. PASS.
- 10 Singletons: `AuditReader` is registered with `AddSingleton` (`ServiceCollectionExtensions.cs:40`). PASS.
- 4 Fail closed: hashing uses plain JSON options so an undefined enum cannot fail an audit write. The decision is logged and the existing test is unchanged. PASS.
- The `Query` and `VerifyChain` methods are read-only, so there is still no update or delete path. PASS.

## Findings
- [NIT] `AuditReader.cs:22-23` — `Query` and `VerifyChain` are two separate lock acquisitions, so events and `chainValid` can come from different snapshots under concurrent writes. A false result is impossible (the chain is append-only), but the pair is not atomic. → Verify the fetched `events` list directly with `AuditChain.Verify`.
- [NIT] The ticket and README state that tail truncation is undetectable. This is documented and acceptable for this scope.

VERDICT: PASS
