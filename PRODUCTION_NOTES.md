# Production notes

What this build fakes and what production would need. Everything here is in memory today.
Longer target design (async outbox, key-value data model, real model, scaling): [docs/PRODUCTION_DESIGN.md](docs/PRODUCTION_DESIGN.md).

## Auth
- Today: identity from `X-Tenant-Id`, `X-User-Id`, `X-User-Role` headers (shape-checked, 401 if missing).
- Production: validated JWT claims from an identity provider; roles and tenant from the token, never the request.

## Tenant isolation
- Today: every store method takes `tenantId` and filters by it; cross-tenant ids look like missing ones (404).
- Production: tenant-scoped queries plus row-level security, per-tenant keys, and isolation tests in CI.

## Audit storage
- Today: append-only in-memory log, per-tenant gap-free sequence, ids/codes/hashes only.
- Production: durable append-only store (WORM), hash chain and signing (T-015), retention and export.
- Known gap: if the final `action.executed` write fails after the handler ran, the caller gets a 500 while the
  action happened. Production needs a transactional outbox so the outcome is recorded exactly once.

## Observability
- Today: one structured log line per run with run id, codes and hashes. No question or evidence text.
- Production: OpenTelemetry traces and metrics (blocked/denied/invalid rates, model failures), alerting on audit
  write failures and injection flags.

## Retries and idempotency
- Today: not built (T-007). `Idempotency-Key` is accepted and length-checked but not used for deduplication, so a retry re-runs the action.
- Production: keys scoped by `(tenantId, key)`, bound to a request fingerprint, reserved only for authorized runs.

## Rate limiting
- Today: none. Header ids are length-limited so audit memory cannot grow without bound.
- Production: per-tenant and per-user limits at the gateway, plus a cap on model calls and evidence size.

## Legal and compliance
- Today: fake data, no PII, no real model.
- Production: data residency, retention and deletion rules for audit, DPA with the model vendor, human-oversight
  records for regulated decisions, and a review of what may be sent to a model.

## Scaling
- Today: singleton in-memory stores, lock per store; one process only.
- Production: stateless API behind a load balancer, shared stores, partition audit and idempotency by tenant,
  async model calls with timeouts and a circuit breaker.

## .NET specifics
- Replace `TimeProvider.System` and in-memory stores through the interfaces in `Core` (`IAuditLog`, stores, `IRiskModel`).
- Replace `MockRiskModel` with a real client behind `IRiskModel`; keep the strict parser and fail-closed rule.
- Keep `Core` free of ASP.NET references so every adapter (API, queue consumer) gets the same checks.
- Register stores as singletons only; scoped or transient would silently reset audit state per request.
