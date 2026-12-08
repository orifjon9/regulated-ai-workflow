---
paths:
  - "src/RegulatedWorkflow.Api/**"
---
# API adapter rules

The API is a thin adapter: HTTP in, `WorkflowRequest` to Core, `WorkflowResponse` out. No business logic.

- Identity only from headers `X-Tenant-Id`, `X-User-Id`, `X-User-Role`; any missing → 401 ProblemDetails.
  Never read tenant, user or role from the body. (In production these come from JWT claims.)
- `Idempotency-Key` header → `WorkflowRequest.IdempotencyKey`.
- Request validation with `builder.Services.AddValidation()` and DataAnnotations on the request DTO.
- Register Core with `AddRegulatedWorkflowCore()` only; never register stores yourself, never as Scoped/Transient.
- Status codes exactly as docs/SPEC.md §4. Workflow outcomes (blocked, denied, invalid) are 200.
- Errors: generic ProblemDetails. No exception messages or stack traces in responses.
- JSON: enums as snake_case strings (`JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)`).
- Endpoints: `POST /api/workflows/run`, `GET /api/audit` (auditor only, else 403), `GET /health`. Nothing else.
- Keep `requests.http` in sync with the scenarios in docs/SPEC.md and the architecture guide.
