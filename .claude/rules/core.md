---
paths:
  - "src/RegulatedWorkflow.Core/**"
---
# Core rules

Core holds every security rule. Adapters must not be able to bypass anything here.

- **Pure and deterministic:** no `DateTime.Now/UtcNow` (inject `TimeProvider`), no `Random`, no
  `HttpClient`, no `Console`, no file system, no environment variables, no ASP.NET references.
  (The write hook blocks these.)
- **Tenant:** every store method takes `tenantId` and filters by it. No lookup by ID alone. Tenant comes
  only from `WorkflowRequest.TenantId`.
- **Trust boundary:** `IRiskModel` returns a string. `RiskOutputParser` is the only way model output enters
  the system: unknown members disallowed, string enums only, required members, citations ⊆ this run's
  documents. Any failure → `RiskLevel.High` with reason `model_output_invalid`. Never throw for bad model output.
- **Rules read metadata only:** `Kind`, `Tags`, `DataCategories`. Never `Text`.
- **Escalate only:** `finalRisk = max(modelRisk, ruleRisk)`. No code path lowers risk.
- **Recommendation sentence comes from code**, chosen by final risk.
- **Gate order is fixed:** role → threshold → approver given → approver in tenant → approver role → not self.
- **Audit before execute:** `action.attempted` is appended before the handler runs; if `Append` throws,
  the handler must not run.
- **Safe logging:** audit events and `ILogger` calls carry IDs, codes and hashes, never question text,
  snippets or document content.
- **Idempotency:** reserve only after the gate authorizes; key scoped by tenant; fingerprint checked;
  release on handler failure; never cache blocked/denied results.
- **Thread safety:** shared state in `ConcurrentDictionary` or behind `lock`; stores registered as singletons
  in `AddRegulatedWorkflowCore()`.
- **Results, not exceptions,** for expected business outcomes (blocked, denied, invalid, not found).
- Comments explain *why* (the security reason), not *what*.
