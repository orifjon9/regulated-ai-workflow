---
id: T-009
title: Minimal API adapter and requests.http
status: draft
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
- [ ] AC1 — missing any identity header → 401 ProblemDetails.
- [ ] AC2 — scenario 1 returns 200 with exactly the SPEC §4 response shape (`actionStatus: "blocked_pending_approval"`).
- [ ] AC3 — invalid body (missing `question`) → 400; unknown action → 400 and an `action.attempted` audit event.
- [ ] AC4 — tenant-a asking for `vendor-q` → 404 with the same body as an unknown vendor.
- [ ] AC5 — error responses contain no exception messages or stack traces.

## Tests
- `ApiTests.MissingIdentity_401` → AC1
- `ApiTests.Scenario1_ShapeMatchesSpec` → AC2
- `ApiTests.InvalidInput_400` → AC3
- `ApiTests.CrossTenantVendor_SameAsUnknown404` → AC4
- AC5 by inspection of the exception handler (noted in the log)

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
