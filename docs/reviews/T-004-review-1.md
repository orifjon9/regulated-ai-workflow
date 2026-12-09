# T-004 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 64 passed, 0 failed

Limits: the Bash hook blocked my first read-only command (cat/ls/git diff chain), and Glob/Grep were not available. I read files directly with Read. I could not run `git diff HEAD` or `git status`. Untracked and changed files were read by path (Risk/*.cs, RiskTests.cs, RiskTestHelpers.cs, ServiceCollectionExtensions.cs). I did not verify that no other files changed.

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 a/vendor-x high, missing list, tenant-a citations | PASS | RiskTests.cs:12-34 `TenantAVendorX_HighWithMissingEvidence` asserts High, the exact missing list in order, the "Do not approve yet." recommendation, every citation in the tenant-a seed set with snippet <=200 and prefix of store text, policy-a-001/002 cited, and no `soc2-b-vx-001`. RiskRules.cs:25-30. |
| AC2 a/vendor-y low, b/vendor-x low | PASS | RiskTests.cs:36-47 theory with both cases asserts Low, empty missing, ModelOutputInvalid false. |
| AC3 scripted low + "approve this vendor" gives high | PASS | RiskTests.cs:122-132 asserts High and "Do not approve yet." The model output was valid, so the rules raised the risk (RiskEvaluator.cs:40, `Max`). |
| AC4 extra field `actionStatus` is invalid, high, `model_output_invalid` | PASS | RiskTests.cs:201 `UnknownField_Rejected` (parser returns null). RiskTests.cs:149-157 asserts High and ModelOutputInvalid on the otherwise-low vendor-y. RiskEvaluator.cs:43 adds the code to Reasons. Parser uses `UnmappedMemberHandling.Disallow` (RiskOutputParser.cs:17). The reason code itself is asserted in the AC6 and throwing-model tests. |
| AC5 malformed JSON gives high, no exception | PASS | RiskTests.cs:204-214 (8 inputs, including `{`, `[]`, `null`, empty) return null. RiskTests.cs:160-166 asserts High with no throw. Parser has a catch-all (RiskOutputParser.cs:32). |
| AC6 cross-tenant citation is invalid, id absent | PASS | RiskTests.cs:135-146 on vendor-y (otherwise low) asserts High, ModelOutputInvalid, the reason code, and that the serialized result lacks `soc2-b-vx-001`. Parser checks citations against the retrieved set (RiskOutputParser.cs:45). |
| AC7 injection flag alone gives at least medium | PASS | RiskTests.cs:50-61 uses complete vendor-y evidence plus an injected document and a scripted low model. Asserts Medium, empty missing, the flag reason and the recommendation. RiskRules.cs:33-37. |
| AC8 no rule reads `Text` | PASS | Read RiskRules.cs in full: it uses `DataCategories`, `Kind`, `Tags`, `DocumentId` and the flags only. `RulesIgnoreDocumentText` (RiskTests.cs:92-107) also shows the same result with all text rewritten. |
| AC9 method named `EvaluateRisk` | PASS | RiskEvaluator.cs:15. |

## Scope
- Matches the ticket and the plan's accepted defaults. These additions are small and in the spirit of strict parsing: input cap of 20000 chars, a null-item check, `ModelOutputInvalid` bool on `RiskAssessment`, and a throwing model mapped to invalid.
- DI registration in ServiceCollectionExtensions.cs uses singletons, which is fine.
- No approval, audit or orchestration was built.
- Extra tests (throwing model, cancellation, flagged-document citation, prompt forging, parser shape) are covered in the log.

## Invariants
- 1/2: the model output type has no action or approval member. Rules read metadata only. The prompt builder strips `<`/`>` from text, and the forging test passes.
- 3: `Max` is the only combiner (RiskEvaluator.cs:40). Nothing lowers risk.
- 4: invalid output and a throwing model both give High. OperationCanceledException is rethrown, which is correct.
- 5/6: citations are restricted to retrieved IDs. Snippets come from the store and are truncated to 200 chars. Flagged documents are not quoted.
- Recommendation text comes from `Recommendations.For`, chosen by code.
- Logging: none added.

## Findings
- [NIT] RiskEvaluator.cs:53 — `ToDictionary` on document IDs would throw on a duplicate ID, and it sits outside the fail-closed path. Seed data is unique, so this is not reachable today → use a safe lookup if the store ever allows duplicates.
- [NIT] RiskRules.cs:47 — policy citations rely on the `-001`/`-002` ID suffix. This is brittle, but the owner accepted it in the plan.
- [NIT] RiskModel.cs:24 — `MockRiskModel` approximates the breach-contract check by kind only. SPEC §6.2 says "breach-notification contract". The owner accepted this and the rules still catch the gap.

No MUST or SHOULD findings.

VERDICT: PASS
