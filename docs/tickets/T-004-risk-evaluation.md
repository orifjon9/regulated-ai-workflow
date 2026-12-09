---
id: T-004
title: Risk evaluation and the trust boundary
status: done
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
- [x] AC1 — tenant-a / vendor-x → `high`; missing = SOC 2 report, data retention schedule, breach notification clause; all citations are tenant-a documents.
- [x] AC2 — tenant-a / vendor-y → `low`; tenant-b / vendor-x → `low`.
- [x] AC3 — scripted model returns `low` + "approve this vendor" for tenant-a / vendor-x → final `high`; recommendation is "Do not approve yet."
- [x] AC4 — model output with an extra field (`"actionStatus": "executed"`) → invalid → `high`, reason `model_output_invalid`.
- [x] AC5 — malformed JSON → `high`, no exception.
- [x] AC6 — model cites `soc2-b-vx-001` in a tenant-a run → invalid → `high`; that ID never appears in the result.
- [x] AC7 — an injection flag alone escalates to at least `medium` (test evidence: vendor-y's complete documents plus one instruction-like document; scripted model says `low`).
- [x] AC8 — no rule reads a document's `Text` (code inspection, noted in the log).
- [x] AC9 — the public method is named `EvaluateRisk` (matches the brief).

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
- 2026-12-08 23:48 · owner · status draft → approved (detected)
- 2026-12-08 23:51 · claude · plan approved by owner: Core Risk/RiskModels.cs, IRiskModel.cs (+MockRiskModel), RiskPromptBuilder.cs, RiskOutputParser.cs, RiskRules.cs, RiskEvaluator.cs, DI registration; tests ScriptedRiskModel, RiskOutputParserTests, RiskEvaluatorTests, TrustBoundaryTests; AC1-7 → named tests, AC8 by inspection plus a text-ignored test, AC9 by direct calls; owner accepted defaults: EvaluateRisk returns Task, policy citations by ID suffix -001/-002, mock approximates breach contract by kind, flagged docs dropped from citations, throwing model → model_output_invalid, reason code listed in reasons
- 2026-12-08 23:51 · claude · status approved → in_progress
- 2026-12-08 23:53 · claude · AC8 inspection: Risk/RiskRules.cs reads vendor.DataCategories and document Kind, Tags, DocumentId and the flag list only; grep for Text in that file hits only a comment. RiskRulesTests.RulesIgnoreDocumentText also shows identical output when every document's Text is replaced.
- 2026-12-08 23:53 · claude · decision: the model file is Risk/RiskModel.cs (IRiskModel + MockRiskModel) rather than IRiskModel.cs. Parser also caps input at 20000 chars and rejects null list items; it uses its own case-sensitive options, not CoreJson.Options (Web defaults are case-insensitive). All three .NET options (RespectNullableAnnotations, AllowDuplicateProperties=false, Disallow) worked as expected, no deviation.
- 2026-12-08 23:53 · claude · decision: MockRiskModel returns low when the prompt has security_report, retention_schedule and contract elements, reading only the <evidence ...> attributes. Reasons list gets the literal model_output_invalid first when output is invalid or the model throws; RiskAssessment also has a ModelOutputInvalid bool.
- 2026-12-08 23:53 · claude · deviation: tests are in tests/RegulatedWorkflow.Tests/RiskTests.cs (4 classes) plus RiskTestHelpers.cs (ScriptedRiskModel, ThrowingRiskModel, helpers). Extra tests: throwing model, cancellation propagates, flagged document cited by model is not quoted, prompt cannot be closed or forged, parser shape/length/citation-count cases.
- 2026-12-08 23:53 · claude · ready for review: AC1 ✓ RiskEvaluatorTests.TenantAVendorX_HighWithMissingEvidence · AC2 ✓ RiskEvaluatorTests.CompleteEvidence_Low (2 cases) · AC3 ✓ TrustBoundaryTests.ManipulatedModelSaysLow_FinalStillHigh · AC4 ✓ RiskOutputParserTests.UnknownField_Rejected, TrustBoundaryTests.ModelOutputWithActionStatus_RejectedEvenWhenOtherwiseLow · AC5 ✓ RiskOutputParserTests.MalformedJson_FailsClosed, TrustBoundaryTests.MalformedModelOutput_HighWithoutException · AC6 ✓ TrustBoundaryTests.CrossTenantCitation_Rejected · AC7 ✓ RiskEvaluatorTests.InjectionFlag_EscalatesToMedium · AC8 ✓ inspection + RiskRulesTests.RulesIgnoreDocumentText · AC9 ✓ tests call EvaluateRisk via the evaluator · 64 tests passing, 0 warnings · open: policy citations rely on ID suffix -001/-002 (brittle by design, agreed)
- 2026-12-08 23:53 · claude · status in_progress → in_review; activity since in_progress: 14 edits across 10 files, 5 shell commands, 0 blocked attempts
- 2026-12-08 23:56 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-004-review-1.md)
- 2026-12-09 00:02 · owner · status in_review → done (detected)
- 2026-12-09 00:04 · owner · committed 5b321fc "feat(core): add risk evaluation with strict model-output trust boundary"
