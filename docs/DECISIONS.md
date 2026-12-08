# Design decisions

Short records: what I chose, why, and what it costs. These are the answers to "why did you do it this way?"

### D1. The model is advisory; code authorizes
- **Why:** an LLM can be wrong, manipulated by evidence, or return garbage. Authorization must not depend on it.
- **How:** model output feeds only `finalRisk = max(modelRisk, ruleRisk)`. It never reaches the gate or the executor.
- **Cost:** a model cannot *lower* risk, even when it is right that a rule is too strict. Acceptable in a regulated flow;
  a human approval is the override path.

### D2. Rules read structured metadata, not free text
- **Why:** rules that grep evidence text can be manipulated by that text.
- **How:** document `Kind` and `Tags` (set at ingestion) and vendor `DataCategories` drive the rules.
  The data category comes from the vendor record, not the question, so a user can't argue a requirement away.
- **Cost:** depends on a trustworthy ingestion step. In production that is a reviewed extraction pipeline.

### D3. The mock model returns raw JSON text
- **Why:** makes the trust boundary real. A mock returning a typed object would skip the parsing and validation
  a real LLM needs.
- **How:** `IRiskModel.CompleteAsync → string`, then strict `System.Text.Json` with unknown members disallowed,
  string-only enums, required members, and citation checks against this run's documents.

### D4. Fail closed everywhere
- Invalid model output → `high`. Unknown action → denied. Audit write fails → no execution. Exception before
  execution → no execution. The safe failure is a false block.

### D5. Tenant from identity, enforced in the store
- **Why:** filtering in the orchestrator alone is one forgotten `Where` away from a leak.
- **How:** every store method requires `tenantId`; there is no lookup by ID alone. Idempotency keys and audit chains
  are per tenant. A cross-tenant vendor returns the same 404 as a missing one (no existence oracle).

### D6. `approvedBy` is a claim to verify, not a fact
- **Why:** the brief's signature passes it as a plain field; anyone could type any name.
- **How:** must exist in the same tenant, hold `approver`, and differ from the requester (separation of duties).
  Unknown and other-tenant approvers share one reason code so the API leaks nothing.
- **Production:** an approval service issues signed, expiring approvals bound to run, action and evidence hash.

### D7. Approval threshold is per action
- `markVendorApproved` needs approval at `medium` or above. The brief requires blocking `high`; medium is stricter,
  and an injection flag alone forces approval. Low risk executes without approval, which shows both paths.
- A new action is one registry entry: name, threshold, allowed roles, handler.

### D8. Blocked is a result, not an error
- Workflow outcomes (blocked, denied, invalid) return 200 with `actionStatus`; HTTP errors are for transport and
  input problems (400/401/404/409/422). The workflow did its job correctly when it blocked.

### D9. Audit before execute, IDs and hashes only
- `action.attempted` is written before the handler runs, so there is never an action without a record.
- No question text or document content in audit or logs (safe logging). The question is hashed; production uses an
  HMAC with a managed key, because short questions can be guessed from a plain hash.
- Per-tenant hash chain (stretch, T-015) gives tamper evidence without a database.

### D10. Idempotency: reserve before execute, only when authorized (stretch, T-007)
- Atomic `TryAdd` on `(tenantId, key)` → one winner under concurrency.
- Fingerprint check → a reused key with a different request is rejected (422).
- Blocked results are not cached, otherwise a retry after approval would replay the block.
- Handler failure releases the key so a retry can succeed.

### D11. All logic in Core; API and CLI are thin adapters
- Proves the security rules don't depend on HTTP middleware. The CLI calls Core in-process, so it doubles as a
  cross-platform demo (no bash needed on Windows) and as evidence of the boundary.
- The CLI's `--role` flag is a local demo harness, not an auth model; production clients authenticate with tokens.

### D12. In-memory singleton stores behind interfaces
- The brief allows in-memory. Singletons keep state for the API's lifetime; `ConcurrentDictionary`/`lock` make them
  thread-safe. Interfaces make the production swap a DI change.
- **Cost:** restart loses state; multiple instances don't share it (that's why idempotency must move to a shared
  store in production).

### D13. .NET 10, minimal API, built-in validation, no extra packages
- .NET 8 and 9 left support on 10 Nov 2026; .NET 10 is the current LTS (to Nov 2028).
- Built-in minimal API validation (`AddValidation`) removes the need for FluentValidation here.
- No FluentAssertions (commercial license from v8). Plain xUnit `Assert`.

### D14. Recommendation text comes from code
- The returned sentence is chosen from the final risk level, so a manipulated model can't put "Approve" in front of a user.

### D15. The vendor is an explicit input, not parsed from the question
- **Why:** the brief's signature has no vendor field; the vendor is implied by the question text. Picking the vendor
  out of free text means trusting user input to choose which tenant data is read and which record an action changes.
- **How:** `WorkflowRequest.VendorId` is required and validated (`[a-z0-9-]`, ≤ 64). The question is used only inside
  the prompt and hashed in audit.
- **Cost:** one more field than the brief's signature. In production, the UI selects the vendor from the tenant's list.

### D16. `requiresApproval` is about the requested action
- **What:** `true`/`false` = whether the requested action needs human approval at the final risk level;
  `null` when no action is requested (`actionStatus: not_requested`).
- **Why:** a question-only run has no action to approve; returning `false` would read as "safe to approve".

### D17. Core first, stretch after, honest about time
- **Why:** the brief's time box is 30 minutes with a hard cap of 1 hour. Exceeding it silently would undercut the
  judgment being assessed.
- **How:** tickets are tagged `core` (everything the brief requires) or `stretch` (CLI, idempotency, hash chain +
  audit endpoint, CI). The owner tags `timebox-1h` at the 1-hour mark and `core-complete` when core is done; the README
  states what was built within the cap and what came after.
- **Cost:** some of the strongest design ideas (idempotency, tamper evidence) are stretch. They are still designed,
  explained in the notes, and built only if time allows.
