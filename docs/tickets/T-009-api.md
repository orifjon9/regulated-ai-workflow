---
id: T-009
title: Minimal API adapter and requests.http
status: done
tier: core
depends_on: [T-008]
spec: ["Brief: small backend/API", "SPEC §2", "SPEC §4", ".claude/rules/api.md"]
estimate: 10m
---
## Goal
A thin HTTP adapter over Core: identity from headers, validated input, documented status codes.

## In scope
- `POST /api/workflows/run`, `GET /health`.
- Identity from `X-Tenant-Id`, `X-User-Id`, `X-User-Role`; `Idempotency-Key` header passed through (used by T-007).
- `AddValidation()` + DataAnnotations on the request DTO; generic ProblemDetails; snake_case string enums.
- Status codes per SPEC §4.
- `requests.http` covering the core scenarios (1, 2, 4–10 and a question-only request).

## Out of scope
- `GET /api/audit` (T-015, stretch). Real authentication, OpenAPI UI, rate limiting (production notes only).

## Acceptance criteria
- [x] AC1 — missing any identity header → 401 ProblemDetails.
- [x] AC2 — scenario 1 returns 200 with exactly the SPEC §4 response shape (`actionStatus: "blocked_pending_approval"`).
- [x] AC3 — invalid body (missing `question`) → 400; unknown action → 400 and an `action.attempted` audit event.
- [x] AC4 — tenant-a asking for `vendor-q` → 404 with the same body as an unknown vendor.
- [x] AC5 — error responses contain no exception messages or stack traces.

## Tests
- `ApiTests.MissingIdentity_401` → AC1
- `ApiTests.Scenario1_ShapeMatchesSpec` → AC2
- `ApiTests.InvalidInput_400` → AC3
- `ApiTests.CrossTenantVendor_SameAsUnknown404` → AC4
- AC5 by inspection of the exception handler (noted in the log)

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 17:58 · owner · status draft → approved (detected)
- 2026-12-09 18:01 · claude · plan approved by owner: Api Program.cs, RunWorkflowBody.cs, WorkflowEndpoints.cs, repo-root requests.http; tests ApiTests.cs (WebApplicationFactory, one factory per test); AC1-4 → named tests, AC5 inspected plus two 500-path tests; owner accepted defaults: I number the scenarios in requests.http myself (SPEC has no scenario table), edge validation 400s are not audited, invalid role header → 401, error bodies generic and identical for cross-tenant and unknown vendor (no run id, no traceId), test-only throwing middleware lives in tests, no GET /api/audit, no new packages
- 2026-12-09 18:01 · claude · status approved → in_progress
- 2026-12-09 18:03 · claude · AC5 inspection: every non-200 body is built from a fixed title in WorkflowEndpoints.Problem (no run id, no input echoed, no exception text); anything unhandled goes through UseExceptionHandler + AddProblemDetails, which writes the generic 500 body. traceId is removed in CustomizeProblemDetails. Also proven by CoreFailure_500_HasNoInternals and UnhandledException_500_HasNoInternals.
- 2026-12-09 18:03 · claude · decision: first test run exposed two defects in my own code, both fixed in Program.cs without touching the tests. (1) In Development, bad bodies (malformed JSON, empty body, unexpected member) throw BadHttpRequestException, which my exception handler reported as 500; fixed with RouteHandlerOptions.ThrowOnBadRequest = false so every environment answers 400. (2) The framework added a per-request traceId, so the two 404 bodies differed; removed in CustomizeProblemDetails. Correlation is by run id in logs and audit, not by an error body.
- 2026-12-09 18:03 · claude · decision: body DTO RunWorkflowBody carries no tenant, user or role; UnmappedMemberHandling.Disallow makes an extra member such as tenantId a 400. Role header is matched by snake_case name ignoring case; numbers and unknown names are 401. Rejected(InvalidRequest or UnknownAction) → 400, VendorNotFound → 404, Failed or unhandled → 500, Completed → 200. Edge validation 400s happen before Core, so they write no audit event. Program is declared public partial for WebApplicationFactory. No new packages.
- 2026-12-09 18:03 · claude · decision: requests.http numbers the scenarios 1 to 15 myself (SPEC has no scenario table): 1 blocked, 2 question only, 3 valid approver, 4 self-approval, 5 other-tenant approver, 6 unknown approver, 7 viewer as approver, 8 viewer requester, 9 low-risk vendor-y, 10 tenant-b vendor-x, 11a/11b cross-tenant vs unknown 404, 12 unknown action, 13 no identity, 14 invalid body, 15 body tenantId. T-012 README can reuse the list. The file defaults to http://localhost:5000; not run against a live server in this session, only via the test host.
- 2026-12-09 18:03 · claude · deviation: tests are all in tests/RegulatedWorkflow.Tests/ApiTests.cs with an ApiHost helper (one app per test). Extra tests: question only, valid approver, viewer denied with 200, role case, over-long question, idempotency key pass-through, health, other routes do not exist, both 500 paths.
- 2026-12-09 18:03 · claude · ready for review: AC1 ✓ ApiTests.MissingIdentity_401 (6 cases) · AC2 ✓ ApiTests.Scenario1_ShapeMatchesSpec · AC3 ✓ ApiTests.InvalidInput_400 (8 cases), OverLongQuestion_400, UnknownAction_400AndAudited · AC4 ✓ ApiTests.CrossTenantVendor_SameAsUnknown404 · AC5 ✓ inspection + CoreFailure_500_HasNoInternals, UnhandledException_500_HasNoInternals · 183 tests passing, 0 warnings · open: scenario numbering to confirm, edge 400s are not audited, requests.http not run against a live server
- 2026-12-09 18:03 · claude · status in_progress → in_review; activity since in_progress: 13 edits across 6 files, 4 shell commands, 0 blocked attempts
- 2026-12-09 18:28 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-009-review-1.md)
- 2026-12-09 18:30 · owner · status in_review → done (detected)
- 2026-12-09 18:41 · owner · committed 3034001 "feat(api): add minimal API adapter and requests.http"
