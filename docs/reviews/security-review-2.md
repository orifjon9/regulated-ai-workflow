# Security review 2
BUILD/TEST: build succeeded, 0 warnings, 0 errors. 194 tests passed, 0 failed, 0 skipped.

Scope: uncommitted changes in `Program.cs`, `WorkflowEndpoints.cs`, `ApiTests.cs`, `AuditTests.cs` and `OrchestratorTests.cs`, plus the ticket docs and the earlier review files. Core was not changed in this diff. I did not re-read Core beyond what the diff calls into. A shell restriction blocked a full file listing, so the review number comes from the existing `security-review-1.md`.

## Findings
[LOW] src/RegulatedWorkflow.Api/WorkflowEndpoints.cs:49 — `RequireIdentity` matches the path with `StringComparison.Ordinal`, but ASP.NET routing is case-insensitive and also accepts a trailing slash. A request to `/API/workflows/run` or `/api/workflows/run/` skips the middleware. With no identity and a bad body, it then gets the 400 validation response before the handler's 401 safety net runs. That is the leak the middleware was added to prevent. → Compare with `OrdinalIgnoreCase` and tolerate a trailing slash. A sturdier option is an endpoint filter on the route, or `.AddEndpointFilter` that runs before binding, so the check cannot drift from the routing rules.

[LOW] src/RegulatedWorkflow.Api/WorkflowEndpoints.cs:25 — The `Idempotency-Key` header goes into `WorkflowRequest` with no length or character bounds, although `X-Tenant-Id` and `X-User-Id` are now bounded for the same reason (unbounded keys in shared stores). If Core stores the key as given, a caller can grow the idempotency store with very large keys. → Apply the same `IdShape`-style check to the key, or have Core reject oversized keys. Return 400 or treat the key as invalid.

[LOW] tests/RegulatedWorkflow.Tests/ApiTests.cs:89-103 — `BadlyShapedIds_401AndNothingAudited` percent-encodes its inputs with `Uri.EscapeDataString`. Every case therefore contains `%` and is rejected for that reason alone. The space, slash and non-ASCII cases never reach the regex as those characters, so the test gives false confidence about them. → Also test the raw characters that the HTTP client allows. Alternatively, unit-test `IdShape` directly, and keep one `%`-containing case.

[LOW] src/RegulatedWorkflow.Api/WorkflowEndpoints.cs:9-96 — `.claude/rules/api.md` lists `GET /api/audit` (auditor only, else 403), but this diff and file contain no such endpoint. I did not check whether it is deferred to another ticket. → Confirm that a ticket covers it. If not, record the deviation. This is not a security hole, because the endpoint is absent.

## Checklist notes
- Identity comes only from headers. The tenant is never read from the body, and `UnmappedMemberHandling.Disallow` rejects a body `tenantId`.
- Header IDs are bounded to `[A-Za-z0-9._-]{1,64}` with `\z`, so there is no trailing-newline bypass.
- Roles are parsed by name only, so numeric roles are rejected.
- Error bodies use fixed titles with the `traceId` removed. Cross-tenant and missing vendors both map to the same 404.
- The new tests (parallel audit writes, parallel approved runs, failed audit write on `action.failed`) cover concurrency and fail-closed behaviour. They use assertions on sequence uniqueness and gap-free audit. They do not weaken anything.
- No new packages. No logging changes.

## Missing tests
- Identity check on case-variant and trailing-slash paths with a bad body (finding 1).
- `Idempotency-Key` length and shape bounds (finding 2).
- Raw (non-percent-encoded) bad characters in the tenant and user headers.
- `GET /api/audit` auditor-only behaviour, if the endpoint is in scope.

VERDICT: CHANGES REQUESTED
