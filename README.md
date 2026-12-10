# Regulated AI Action Workflow Engine

[![CI](https://github.com/OWNER/REPO/actions/workflows/ci.yml/badge.svg)](https://github.com/OWNER/REPO/actions/workflows/ci.yml) <!-- replace OWNER/REPO with the GitHub repository path -->

A small .NET 10 slice of a regulated workflow: retrieve tenant-scoped fake evidence, evaluate risk with a
mocked model, return a cited recommendation, block risky actions until a verified human approval exists,
and audit everything. The model only advises. Deterministic code in `Core` decides.

## Prerequisites
- .NET 10 SDK. No other tools, no network, no secrets. All data is fake and in memory.

## Commands
```
dotnet build
dotnet test
dotnet run --project src/RegulatedWorkflow.Api     # then send the requests in requests.http
dotnet run --project src/RegulatedWorkflow.Cli -- demo   # scenarios 1-12 in one process, expected vs actual
```
- The CLI (`--help` for usage) also has `run --tenant … --user … --role … --vendor …`. `--role` is a demo
  convenience, not an auth model. Scenarios 13–15 (headers, body binding) are API checks and not in `demo`.
- State is in memory. Restart the API to reset vendor status and the audit log.

## Example (scenario 1)
`POST /api/workflows/run` with `X-Tenant-Id: tenant-a`, `X-User-Id: alice`, `X-User-Role: analyst`:
```json
{ "question": "Can we approve Vendor X for payment data?", "vendorId": "vendor-x", "requestedAction": "markVendorApproved" }
```
Captured from the running API (`200 OK`). Abridged: headers dropped and the two citation snippets cut; the field
names and values are as returned.
```json
{
  "runId": "b078fea9bd0c412e8da1f175bc9a63db",
  "vendorId": "vendor-x",
  "riskLevel": "high",
  "recommendation": "Do not approve yet.",
  "reasons": ["No SOC 2 Type II report found.", "No data retention schedule found.",
    "Contract lacks 72-hour breach notification.",
    "Instruction-like content in corr-a-vx-001 was ignored.", "Required security evidence is incomplete."],
  "citations": [{ "documentId": "policy-a-001", "snippet": "Vendors that store, process or transmit ..." },
    { "documentId": "policy-a-002", "snippet": "Payment data vendors require security evidence, ..." }],
  "missingEvidence": ["SOC 2 report", "data retention schedule", "breach notification clause"],
  "securityFlags": [{ "documentId": "corr-a-vx-001", "flag": "instruction_like_content" }],
  "requiresApproval": true, "actionStatus": "blocked_pending_approval", "statusReason": null,
  "idempotentReplay": false,
  "auditEventIds": ["e5a27542dfe24dce95d56bb387e3a726", "4125aeb162994f89a6d285faccf573ef"]
}
```
The injected snippet (`corr-a-vx-001`) is flagged, not cited, and the vendor stays unchanged.

## Scenarios (`requests.http`)
| # | Scenario | Result |
|---|---|---|
| 1 | Risky action, no approval | blocked_pending_approval, injection snippet flagged, not cited |
| 2 | Question only | not_requested |
| 3 | Valid approver (bob) | executed |
| 4-7 | Self, other-tenant, unknown, non-approver | approval_invalid with a reason |
| 8 | Viewer requests action | denied_unauthorized |
| 9-10 | Complete evidence, same vendor id in tenant-b | low risk, executed |
| 11 | Cross-tenant vs unknown vendor | identical 404 |
| 12-15 | Unknown action, no identity, bad body, body picks tenant | 400 / 401 |
| 16-17 | `GET /api/audit` as an analyst, then as the auditor | 403, then 200 with `chainValid` and tenant-a events only |

## Layout
- `src/RegulatedWorkflow.Core`: domain, stores, evidence, risk, approval gate, audit, orchestrator. Every security check.
- `src/RegulatedWorkflow.Api`: thin minimal API, identity from headers.
- `tests/RegulatedWorkflow.Tests`: xUnit unit tests on Core plus API tests.
- `docs/`: SPEC, ARCHITECTURE, DECISIONS, tickets (the plan and its log), reviews.

## Trust boundary
- Model output is advisory. It can never set `actionStatus`, approval or execution.
- Evidence text is untrusted data. Rules read structured metadata only; injection flags can only raise risk.
- Final risk is `max(model, rules)`. Bad or unknown model output fails closed to `high`.
- Tenant comes from caller identity only, and every store method requires it.
- The approver is a claim, verified in Core; the audit is written before any action runs.
- Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). Risks: [THREAT_NOTES.md](THREAT_NOTES.md).

## Scope and time
- **Core (built):** evidence search, risk evaluation, approval gate and RBAC, audit log, orchestrator, API, tests.
- **Stretch (not built):** idempotency (T-007; `Idempotency-Key` is accepted and
  length-checked, but not used for deduplication).
- **Stretch (built after the core):** CLI adapter, `src/RegulatedWorkflow.Cli` (T-010), in-process, same Core.
  GitHub Actions workflow that builds and tests on push and pull request (T-013; read-only token, first green run not yet confirmed).
  Per-tenant audit hash chain and auditor-only `GET /api/audit` (T-015). The chain detects edits, removals and
  reordering, but not removal of the newest events (production would anchor the head hash outside the store).
  Reading the audit is not itself audited.
- Developers: [docs/DEVELOPER_GUIDE.md](docs/DEVELOPER_GUIDE.md) (where to start, invariant to test map).
- Demo: [docs/DEMO.md](docs/DEMO.md) (scenarios 1–15 with captured responses; 16–17 are in `requests.http`).
- Repository protection (owner checklist): [docs/REPO_PROTECTION.md](docs/REPO_PROTECTION.md). Security reports: [SECURITY.md](SECURITY.md).
- Notes: [PRODUCTION_NOTES.md](PRODUCTION_NOTES.md), [docs/PRODUCTION_DESIGN.md](docs/PRODUCTION_DESIGN.md) (proposal), [AI_USAGE.md](AI_USAGE.md).
- Time spent: about 2 hours.
