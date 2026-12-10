# Production design (proposal, not built)

How this slice would grow into a production service. Everything below is a design: nothing here exists in the
code. Today: one process, in-memory singleton stores, mock model, identity from headers. The short list the
brief asks for is in [PRODUCTION_NOTES.md](../PRODUCTION_NOTES.md).

**Rule that does not change:** the model recommends, `Core` authorizes. Moving work to queues, caches or a real
model must never move a security check out of the synchronous path.

## 1. Scaling and performance
- Today: one process; stores guarded by `lock` / `ConcurrentDictionary`.
- Production: stateless API instances behind a load balancer; autoscale on request rate and queue depth.
- Partition data by `tenantId`: isolates tenants and gives per-tenant throughput limits (noisy neighbours).
- Cache stable reads (tenant policies, user/role directory, vendor metadata) with a short TTL; invalidate on change.
- Evidence retrieval moves from a list scan to a search index with a mandatory tenant filter.
- Model calls: timeout, circuit breaker, evidence size cap, bounded concurrency; answer 429 when the queue is full.
- Why: model latency dominates; protect it and keep everything else cheap and stateless.

## 2. Auth
- Today: `X-Tenant-Id`, `X-User-Id`, `X-User-Role` headers, shape-checked; a stand-in for real auth.
- Production: OIDC / JWT validated at the edge; tenant, user id and role come from signed claims only.
- Map identity-provider groups to `Role`; keep service identities separate from user identities.
- Approvals come from the approver's own authenticated session as signed, single-use records, not an
  `approvedBy` string. Step-up (MFA) for approval actions.
- Why: today anyone who can reach the API can claim any identity.

## 3. Async processing
- Today: audit, gate and action run inline; if the final audit write fails after the handler ran, the caller gets
  a 500 while the action happened (documented gap).
- Production: transactional outbox. The action result and its audit event are stored in one transaction, then
  published to a queue. This closes that gap.
- Audit consumers: hash chaining and signing, export to long-term storage, forward to a SIEM.
- Long actions: the API runs the gate synchronously, then enqueues the action and returns 202 with a status URL.
  Authorization is never asynchronous.
- Review queue: injection flags and escalations create a "needs human review" item.
- Retries with exponential backoff; a dead-letter queue with alerting for failed actions.

```mermaid
flowchart LR
    API["API<br/>validated claims"] --> GATE["Core: evidence, risk, gate<br/>(synchronous)"]
    GATE -->|blocked / denied| RESP["200 result + audit"]
    GATE -->|authorized| OUT[("Outbox<br/>action + audit, one transaction")]
    OUT --> Q[["Queue"]]
    Q --> ACT["Action worker"]
    Q --> AUD["Audit consumer<br/>chain, sign, export"]
    ACT -->|fails| DLQ[["Dead-letter queue + alert"]]
```

## 4. Key-value data model
- Today: in-memory stores behind interfaces (`IVendorStore`, `IAuditLog`, ...). The interfaces are the swap points.
- Production: a key-value / document database; partition key `tenantId`, sort key by type and id
  (document, vendor, user, policy). The data-access layer exposes no cross-partition read.
- Idempotency records: key `(tenantId, idempotencyKey)`, request fingerprint stored with it, reserved by a
  conditional put, expired by TTL.
- Audit: append-only with a per-tenant sequence enforced by a conditional write. A plain key-value store is not
  enough alone: add immutability (WORM) and a hash chain.
- Encryption at rest with per-tenant keys; point-in-time recovery; tested restores.
- Docs and policies versioned, so an audit event can name the exact version used.

## 5. A real Claude model behind `IRiskModel`
- Today: `MockRiskModel` returns scripted JSON.
- Production: a Claude client behind `IRiskModel`; keep the strict parser and the fail-closed rule.
- Ask for structured (JSON-schema) output so unknown fields still fail closed.
- Use prompt caching for the static policy prompt; use batch or a smaller model for bulk evaluation.
- Route by risk: a cheaper model first, a second opinion for borderline cases.
- Send only what the model needs. Record model id and prompt version in the audit event (ids and hashes only).
- Offline evaluation: a fixed set of injection and edge cases run on every prompt or model change.
- Why: model output stays advisory (`finalRisk = max(model, rules)`), so a better model improves the
  recommendation without changing who authorizes.

## 6. Observability, rate limiting, resilience
- OpenTelemetry traces and metrics: blocked / denied / invalid rates, model failure and injection-flag rates.
- Alerts: audit write failures, a spike in cross-tenant 404s (probing), approval failures per user.
- Limits per tenant and per user at the gateway; request size limits; a token budget per tenant for the model.
- Health and readiness probes; graceful shutdown that drains queued work.

## 7. Deployment and operations
- Containers and infrastructure as code; blue-green or canary releases; secrets in a vault.
- Separate environments per regulated region; backup and restore drills; disaster-recovery targets.
- CI: build, tests, dependency and vulnerability scanning, SBOM (CI is stretch ticket T-013, not built).

## 8. Governance and compliance
- Data residency, retention and deletion rules for audit; legal hold.
- Data-processing agreement with the model vendor; a human-oversight record for each regulated decision.
- Periodic access review of approver and auditor roles; two approvers (four-eyes) for high-impact actions.
