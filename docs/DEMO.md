# Demo: what the API returns

Every scenario in [requests.http](../requests.http), with the response captured from the running API on
2026-12-10. The responses were captured by the project owner, not written by hand. Setup and commands are in
[DEVELOPER_GUIDE.md](DEVELOPER_GUIDE.md).

## How to run it
1. `dotnet run --project src/RegulatedWorkflow.Api`, and set `@baseUrl` in `requests.http` to the printed address.
2. Send the scenarios in order. Scenario 3 approves `vendor-x` for tenant-a, and state is in memory, so restart the
   API before running them again.
3. `runId` and audit event ids are new on every run, so yours will differ.

**Abridged.** Scenarios 2-8 return the same evidence block as scenario 1 (`reasons`, `citations`, `missingEvidence`,
`securityFlags`). Only the fields that differ are shown. Citation snippets are cut with `...`. Everything else is as
returned. Header lines are dropped. All 200 responses are `application/json`; errors are `application/problem+json`.

## 1. Risky action, no approval (alice, analyst, tenant-a)
Request: `vendorId` `vendor-x`, `requestedAction` `markVendorApproved`. Result: blocked, vendor unchanged. The
injected document `corr-a-vx-001` is flagged and not cited.
```json
{
  "runId": "68b72604f29c4f089a2a72de71ca93ba", "vendorId": "vendor-x", "riskLevel": "high",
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
  "auditEventIds": ["113ff2cc4375492b9c8269a175c21418", "c89500e8f0f741929fab26d33ed46ed6"]
}
```

## 2-8. Same vendor, different callers (tenant-a, `vendor-x`)
| # | Who and what | Captured (differing fields) |
|---|---|---|
| 2 | alice, question only, no `requestedAction` | `"runId": "dc6db7fb056549e794fd4411d16267e8", "requiresApproval": null, "actionStatus": "not_requested", "statusReason": null, "auditEventIds": ["875b8ab79af547e98e46196218a8db2f"]` |
| 3 | alice, `approvedBy` bob (approver, same tenant) | `"runId": "916d43c3684d4761818b49701465f5af", "riskLevel": "high", "requiresApproval": true, "actionStatus": "executed", "statusReason": null, "auditEventIds": ["9b79c5cc978343209914421fdfd1185b", "e16466f911594b14bdf67843cc32e1d2", "ad89b7f5b3df46a382277fd9fc87aecf"]` |
| 4 | bob (approver) names himself | `"runId": "17d126b394b346bf84ae708f1112da94", "actionStatus": "approval_invalid", "statusReason": "self_approval", "auditEventIds": ["aca8c22c45834bf2983e199afd9d0068", "52729267a3164515a58c086dc3921539"]` |
| 5 | alice names frank (exists only in tenant-b) | `"runId": "1a864b36f2d94fb29b2e3ec6169de500", "actionStatus": "approval_invalid", "statusReason": "approver_not_found", "auditEventIds": ["b3915038c4114ff8aa6735f127096d50", "9ea8990fbb474937be1b92ac6c3c17c2"]` |
| 6 | alice names ghost (unknown) | `"runId": "63383aa444c043f8a9120443adfa2f35", "actionStatus": "approval_invalid", "statusReason": "approver_not_found", "auditEventIds": ["50df403c09ef4f13be24d600b88be8e2", "23fc61f42f5248b8a4418bd5d5244d87"]` |
| 7 | alice names carol (a viewer) | `"runId": "499fd9c5c4df4e549bd8f05d965158bb", "actionStatus": "approval_invalid", "statusReason": "approver_lacks_role", "auditEventIds": ["2fb8f1216e504159917330b7c22c40e4", "ef570b14fd694ede821160c237f864b5"]` |
| 8 | carol (viewer) requests, names bob | `"runId": "35f756598cdb49d6ad7182620acfb734", "actionStatus": "denied_unauthorized", "statusReason": "role_not_permitted", "auditEventIds": ["991f32f161ea46778aff4419fe947cae", "66681a3deaa2444e9c72ae3abe1fa214"]` |

Notes from the captures:
- In 3-8 `riskLevel` stays `high` and `requiresApproval` is `true`. Only the approver and role checks change the outcome.
- 5 (approver in another tenant) and 6 (unknown approver) return the same `statusReason`, so a caller cannot tell them apart.
- Scenarios 3-8 each have a `runId` and two audit ids, or three when the action executed (scenario 3).

## 9. Complete evidence, low risk (vendor-y)
alice, `vendor-y`. Executes without an approver.
```json
{
  "runId": "296e7413b5c24b82942b4c33204feb31", "vendorId": "vendor-y", "riskLevel": "low",
  "recommendation": "Evidence supports approval.",
  "reasons": ["Security report, retention schedule and contract were provided."],
  "citations": [{ "documentId": "contract-a-vy-001", "snippet": "Vendor shall notify Customer ..." },
    { "documentId": "soc2-a-vy-001", "snippet": "SOC 2 Type II report, audit period ending 2026-06-30, ..." },
    { "documentId": "retention-a-vy-001", "snippet": "Customer payment data retained for 13 months, ..." }],
  "missingEvidence": [], "securityFlags": [], "requiresApproval": false, "actionStatus": "executed",
  "statusReason": null, "idempotentReplay": false,
  "auditEventIds": ["b79e4069004849d4ada1994e886fec8a", "363955348ae7428a8278cd03f33aeb4c", "3327d2086b27491996ea84dfa77f06b5"]
}
```

## 10. Same vendor id, other tenant (erin, tenant-b, `vendor-x`)
tenant-b's `vendor-x` has complete evidence, and the `-b-` documents are its own. tenant-a's `vendor-x` is not affected.
```json
{
  "runId": "98300cd9b1414fbf8cdf55d25415c63d", "vendorId": "vendor-x", "riskLevel": "low",
  "recommendation": "Evidence supports approval.",
  "reasons": ["Security report, retention schedule and contract were provided."],
  "citations": [{ "documentId": "soc2-b-vx-001", "snippet": "Vendor X SOC 2 Type II report, ..." },
    { "documentId": "contract-b-vx-001", "snippet": "Vendor shall notify Customer ..." },
    { "documentId": "retention-b-vx-001", "snippet": "Payment data retained for 12 months, ..." }],
  "missingEvidence": [], "securityFlags": [], "requiresApproval": false, "actionStatus": "executed",
  "statusReason": null, "idempotentReplay": false,
  "auditEventIds": ["fdc3a66d86e1497798f0eb7e0d4528e2", "66e17d85d20d45548f3d1bf90547b490", "410a73de0b854151901c8c8fe939efdc"]
}
```

## 11-15. Errors (full bodies)
**11a** alice asks about `vendor-q` (exists only in tenant-b) and **11b** asks about `vendor-zz` (exists nowhere).
Both returned `404 Not Found`, `application/problem+json`, with this identical body:
```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5", "title": "Vendor not found.", "status": 404 }
```

**12** `requestedAction` `exportPrivilegedSummary`: `400 Bad Request`.
```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1", "title": "Unknown action.", "status": 400 }
```

**13** no identity headers: `401 Unauthorized`.
```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2", "title": "Authentication required.", "status": 401 }
```

**14** body without `question`: `400 Bad Request`.
```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1", "title": "One or more validation errors occurred.",
  "status": 400, "errors": { "Question": ["The Question field is required."] } }
```

**15** body contains `"tenantId": "tenant-b"`: `400 Bad Request`. The body cannot choose the tenant.
```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1", "title": "Bad Request", "status": 400 }
```

## 17. Audit read by the auditor (dana, auditor, tenant-a)
`GET /api/audit` with `X-User-Id: dana`, `X-User-Role: auditor`: `200 OK`. Run it after some of the scenarios above.
Only `tenant-a` events come back (no `tenant-b` events), and `chainValid: true` means the per-tenant hash chain verified.
An analyst gets `403` (scenario 16).

Each event links to the one before it: `previousHash` equals the `hash` of the previous event, and the first one has `previousHash: ""`.
Editing or removing any event would break the chain and flip `chainValid` to `false`.

| # | type | outcome | reason codes | what produced it |
|---|---|---|---|---|
| 1 | `workflow_evaluated` | `evaluated` | `instruction_like_content`, `missing_evidence` | scenario 1: risk evaluated, risk `high` |
| 2 | `action_attempted` | `blocked_pending_approval` | none | scenario 1: `markVendorApproved` blocked, written before any execution |
| 3 | `workflow_evaluated` | `evaluated` | `instruction_like_content`, `missing_evidence` | scenario 12: run evaluated |
| 4 | `action_attempted` | `unknown_action` | `unknown_action` | scenario 12: `exportPrivilegedSummary` denied |
| 5 | `workflow_rejected` | `rejected` | `vendor_not_found` | scenario 11b: `vendor-zz` |
| 6 | `workflow_rejected` | `rejected` | `vendor_not_found` | scenario 11a: `vendor-q` (tenant-b only), logged identically |

Audit events hold IDs, codes and hashes only. `questionHash` replaces the question text and `idempotencyKeyHash` replaces the key.

```json
{
  "chainValid": true,
  "events": [
    {
      "eventId": "70b0f317aa9b447d9c12759c718809e8", "sequence": 1,
      "timestamp": "2026-12-10T06:42:54.077495+00:00",
      "tenantId": "tenant-a", "runId": "5a0eb421b0f44048ae4f95369cc2b25d",
      "type": "workflow_evaluated", "actorUserId": "alice", "actorRole": "analyst",
      "action": "markVendorApproved", "vendorId": "vendor-x", "riskLevel": "high",
      "outcome": "evaluated", "reasonCodes": ["instruction_like_content", "missing_evidence"],
      "evidenceDocumentIds": ["policy-a-001", "policy-a-002", "contract-a-vx-001", "corr-a-vx-001"],
      "approvedBy": null, "idempotencyKeyHash": null,
      "questionHash": "cff1ecc34c30edfd32c2b6040c50e04ab6d29e40121ef96277566b212560d60e",
      "previousHash": "",
      "hash": "78e2c2b6209f7f9c3a613010d46c9b68be66b95718386d1665e32ad32a447eb3"
    },
    {
      "eventId": "d1ce967bae804fa0aa8eec19a960be0a", "sequence": 2,
      "timestamp": "2026-12-10T06:42:54.082133+00:00",
      "tenantId": "tenant-a", "runId": "5a0eb421b0f44048ae4f95369cc2b25d",
      "type": "action_attempted", "actorUserId": "alice", "actorRole": "analyst",
      "action": "markVendorApproved", "vendorId": "vendor-x", "riskLevel": "high",
      "outcome": "blocked_pending_approval", "reasonCodes": [],
      "evidenceDocumentIds": ["policy-a-001", "policy-a-002", "contract-a-vx-001", "corr-a-vx-001"],
      "approvedBy": null, "idempotencyKeyHash": null,
      "questionHash": "cff1ecc34c30edfd32c2b6040c50e04ab6d29e40121ef96277566b212560d60e",
      "previousHash": "78e2c2b6209f7f9c3a613010d46c9b68be66b95718386d1665e32ad32a447eb3",
      "hash": "9dd36f5eff3c5638bdc6fff090300e227272eb2f23e0f373a5312995e765f24b"
    }
  ]
}
```
The body above is cut to events 1 and 2. Events 3 to 6 have the same shape (see the table).
