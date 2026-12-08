---
name: add-workflow-action
description: Add, change or remove a mock action in the workflow engine's ActionRegistry (for example exportPrivilegedSummary), with its approval threshold, allowed roles, handler, audit, idempotency and tests. Use whenever asked to add or modify a workflow action.
---

# Add a workflow action

## 0. Ticket first
This work needs a ticket like any other. If there is no `in_progress` ticket for this action:
draft one in `docs/tickets/` (status `draft`, `tier: stretch`, with a `## Log`) with the parameters from step 1 as
acceptance criteria,
then stop and ask the owner to approve it and run `/ticket`. Do not write code before that.

A new action should be **one registry entry + one handler + tests**. If you find yourself changing
`ApprovalGate`, `AuditLog`, `WorkflowOrchestrator` or `IIdempotencyStore`, stop and tell the user:
the design should not need it, and that is worth discussing before coding.

## 1. Settle the parameters (ask if the user didn't say)
| Parameter | Question | Default for a sensitive action |
|---|---|---|
| Name | camelCase, e.g. `exportPrivilegedSummary` | — |
| ApprovalThreshold | Approval needed at which final risk? `low` = always | `low` (always requires approval) |
| AllowedRequesterRoles | Who may request it? | `analyst`, `approver` |
| Handler effect | What does the mock do? Must be reversible / no I/O | Returns a fake export ID; records it in-memory |
| Idempotency | What makes two requests "the same"? | Default fingerprint (user, action, vendor, approver) |
| Audit extras | Anything to record? IDs only, never content | Export ID |

State the chosen values back in one short list before writing code.

## 2. Implement
1. Handler in `src/RegulatedWorkflow.Core/Actions/` implementing `IActionHandler`. Mock only: no file, network
   or email. Return a small result record. Never put document content in the result.
2. Register it in `ActionRegistry` with the parameters from step 1.
3. Register the handler in DI if handlers are DI-resolved.
4. Do not touch the gate, audit, orchestrator or idempotency code (see the warning above).

## 3. Tests (in `tests/RegulatedWorkflow.Tests/`)
- Without approval at/above threshold → `blocked_pending_approval`, handler not called.
- Valid approver → `executed`, handler called once.
- Disallowed role → `denied_unauthorized`.
- Every attempt writes `action.attempted`; execution writes `action.executed`.
- If T-007 (idempotency) is built: same key twice → handler called once, second response `idempotentReplay = true`.
- Tenant-b approver for tenant-a request → `approval_invalid` (`approver_not_found`).

## 4. Surface it
- Add a request to `requests.http` and, if quick, a CLI `demo` step.
- Add a row to the actions table in `README.md`.

## 5. Verify
- `dotnet build` and `dotnet test` green.
- Ask the `security-reviewer` agent to review the diff.

## Talking points for `exportPrivilegedSummary` (legal context)
- Privileged content (attorney–client) is high impact if exported wrongly, so approval is required at any risk
  level (`ApprovalThreshold = low`).
- Audit records that an export happened, who approved it and the export ID — never the summary text.
- **Duplicate prevention in production:** client sends an `Idempotency-Key`; the service inserts
  `(tenant_id, key, fingerprint, status)` under a unique constraint in the same transaction as the export
  record; the actual delivery goes through a transactional outbox; the delivery worker is at-least-once and
  dedupes on the export ID. "Exactly once" = at-least-once delivery + idempotent consumers.
- Further controls worth mentioning: export watermarking, short-lived download links, recipient allow-list,
  rate limits per tenant, and ethical-wall checks (the requester must be allowed to see the matter).
