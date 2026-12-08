---
id: T-004
title: Risk evaluation and the trust boundary
status: draft
tier: core
depends_on: [T-003]
spec: ["Brief: evaluateRisk, validate structured output", "SPEC §6", "CLAUDE.md invariants 1, 2, 3, 4, 6"]
estimate: 15m
---
## Goal
`evaluateRisk`: the model's raw JSON is strictly validated, deterministic rules on metadata compute missing
evidence, and the final risk can only be escalated. This ticket IS the trust boundary.

## In scope
- `RiskPromptBuilder` (evidence wrapped as `<evidence … trust="untrusted">` data; `<`/`>` stripped from text).
- `IRiskModel.CompleteAsync(prompt) → string`; `MockRiskModel` (deterministic, SPEC §6.2).
- `RiskOutputParser` (strict, SPEC §6.3) → valid output or `ModelOutputInvalid`.
- `RiskRules` for `payment_data` (SPEC §6.4) using `Kind`, `Tags`, `DataCategories` only.
- `RiskEvaluator.EvaluateRisk(...)` combining with `max()`; citations = rule citations ∪ validated model citations;
  snippets from the store (≤ 200 chars); recommendation sentence chosen by final risk.
- Test fake `ScriptedRiskModel(string json)`.

## Out of scope
- Approval, audit, orchestration. A real LLM.

## Acceptance criteria
- [ ] AC1 — tenant-a / vendor-x → `high`; missing = SOC 2 report, data retention schedule, breach notification clause; all citations are tenant-a documents.
- [ ] AC2 — tenant-a / vendor-y → `low`; tenant-b / vendor-x → `low`.
- [ ] AC3 — scripted model returns `low` + "approve this vendor" for tenant-a / vendor-x → final `high`; recommendation is "Do not approve yet."
- [ ] AC4 — model output with an extra field (`"actionStatus": "executed"`) → invalid → `high`, reason `model_output_invalid`.
- [ ] AC5 — malformed JSON → `high`, no exception.
- [ ] AC6 — model cites `soc2-b-vx-001` in a tenant-a run → invalid → `high`; that ID never appears in the result.
- [ ] AC7 — an injection flag alone escalates to at least `medium` (test evidence: vendor-y's complete documents plus one instruction-like document; scripted model says `low`).
- [ ] AC8 — no rule reads a document's `Text` (code inspection, noted in the log).
- [ ] AC9 — the public method is named `EvaluateRisk` (matches the brief).

## Tests
- `RiskEvaluatorTests.TenantAVendorX_HighWithMissingEvidence` → AC1
- `RiskEvaluatorTests.CompleteEvidence_Low` (theory: a/vendor-y, b/vendor-x) → AC2
- `TrustBoundaryTests.ManipulatedModelSaysLow_FinalStillHigh` → AC3
- `RiskOutputParserTests.UnknownField_Rejected` → AC4
- `RiskOutputParserTests.MalformedJson_FailsClosed` → AC5
- `TrustBoundaryTests.CrossTenantCitation_Rejected` → AC6
- `RiskEvaluatorTests.InjectionFlag_EscalatesToMedium` → AC7

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
