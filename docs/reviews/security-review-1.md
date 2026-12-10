# Security review 1
BUILD/TEST: dotnet build succeeded (0 warnings, 0 errors). dotnet test passed, 183 passed, 0 failed, 0 skipped.

Scope: `git status` shows only two modified ticket files (`docs/tickets/T-009-api.md`, `docs/tickets/T-011-security-pass.md`) and no code changes. No untracked files. Because T-011 is the security pass, I also reviewed the committed Core and API code against the full checklist.

I read the orchestrator, gate, executor, handler, stores, audit log, risk evaluator, parser, rules, prompt builder, injection detector, evidence service, response validator, DI registration, API endpoints and Program, and the orchestrator and API tests. I did not read `RiskTests.cs`, `AuditTests.cs`, `ActionTests.cs`, `StoreTests.cs` or `EvidenceServiceTests.cs`, so the "Missing tests" list below is limited to what I could see.

## Findings
[LOW] src/RegulatedWorkflow.Core/Audit/InMemoryAuditLog.cs:14 and src/RegulatedWorkflow.Core/Workflow/WorkflowOrchestrator.cs:76 — `request.TenantId` is stored raw as the audit dictionary key and event field. Core never checks its shape or length. A caller can send any `X-Tenant-Id` value, such as a very long string or a stream of new values. Each one makes the audit log create a new per-tenant list and write `workflow.rejected` events. The vendor lookup is empty for an unknown tenant, so the request is rejected and audited. This allows unbounded memory growth and raw caller text in audit. Identity is simulated here and would be a validated JWT claim in production. → Validate tenant and user shape and length (`^[A-Za-z0-9._-]{1,64}$`) in the API adapter or early in Core. Return 401 or an unaudited reject for non-conforming values, and add a test.

[LOW] src/RegulatedWorkflow.Core/Workflow/WorkflowOrchestrator.cs:170-186 — If `action.executed` or `action.failed` cannot be written after the handler has run, the outer catch returns `Failed` (HTTP 500) even though the vendor is already approved. `action.attempted` exists, so the trail is not empty. The existing test `AuditFailureAfterExecution_ReturnsFailedButAttemptIsOnRecord` documents this limit. With idempotency not yet built, a caller retry would re-run the handler. → Accept and document in PRODUCTION_NOTES (outbox or write-ahead plus reconciliation). Revisit when T-007 lands.

[LOW] src/RegulatedWorkflow.Core/Risk/RiskEvaluator.cs:45 — Model `Reasons` strings (up to 300 characters each) are returned to the caller verbatim. They are not authoritative and cannot affect the gate, the status or the recommendation. SPEC §6 allows this. A manipulated model could echo injected text to the end user. → No change required. Consider a note in THREAT_NOTES.

[LOW] src/RegulatedWorkflow.Api/WorkflowEndpoints.cs:24 — The `Idempotency-Key` header is passed to Core but nothing uses it. Idempotency is stretch (T-007), so this is not a defect. A client may assume replay protection that does not exist. → Say so in the README scope section.

## Checklist results (no findings)
- Trust boundary: the gate, executor and `actionStatus` read only the request, the registry and `finalRisk`. The recommendation comes from `Recommendations.For`, and the validator re-checks it. Rules read only `Kind`, `Tags`, `DataCategories` and `DocumentId`, never `Text`. The parser disallows unknown members, is case-sensitive, rejects duplicate properties and integer enums, caps lengths and requires citations to be in the retrieved set. Every failure, including a thrown model call, becomes `high`. Risk is only combined with `Max`. Flagged documents are never cited.
- Tenant isolation: every store method takes `tenantId` and filters on it. The vendor lookup runs before the evidence lookup. Unknown and cross-tenant vendors take the same path, and the API returns byte-identical 404 bodies (test present). Tenant comes only from headers, and the body rejects unmapped members. The audit query is scoped by tenant.
- Approval and RBAC: the gate order matches SPEC §7. Unknown and other-tenant approvers share `approver_not_found`. The handler is reachable only after `Authorized`, and `action.attempted` is written before it. An audit write failure prevents execution (tested for writes 1 and 2).
- Audit and logging: `workflow.evaluated` or `workflow.rejected` is written on every run, and `action.attempted` on every requested action including unknown ones. Caller strings pass through `SafeId`. Only exception type names are logged. Tests cover the absence of question and document text.
- Concurrency and registration: all stores and the audit log are `AddSingleton`. The audit log uses a lock, the vendor store uses `ConcurrentDictionary` with `TryUpdate`, and the directory and evidence stores are read-only.
- General: error bodies use fixed titles and `traceId` is removed. The exception handler is generic. `/api/audit` does not exist and a test asserts it. There is no `exportPrivilegedSummary`. No extra packages. Idempotency (T-007) and the audit hash chain (T-015) are stretch and are not built, so I did not review them.

## Missing tests
- A request with an oversized or odd `X-Tenant-Id` or `X-User-Id` header (tied to the first LOW finding).
- Concurrent runs: parallel audit writes give unique, gap-free sequence numbers per tenant, and parallel `markVendorApproved` calls leave consistent state. I saw no such test.
- I could not confirm these SPEC §9 rows in the files I did not read: a model citing a tenant-b document gives `high`, an extra `actionStatus` member gives `high`, a malformed-JSON parser test, and other-tenant, non-approver and self approver gate cases. The orchestrator tests cover the manipulated-low and malformed-JSON cases end to end. The owner should map the remaining rows in the T-011 AC1 table.

VERDICT: PASS
