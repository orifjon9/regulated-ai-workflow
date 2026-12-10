# T-012 review 2
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 run everything with README commands | FAIL | `dotnet build` and `dotnet test` pass (run by me). README.md:25 still reads "TODO (owner): paste the real response". README.md:16 says the CLI demo is not built. No fresh-clone run is evidenced. |
| AC2 PRODUCTION_NOTES covers eight topics in bullets | PASS | PRODUCTION_NOTES.md:6-41 has Auth, Tenant isolation, Audit storage, Observability, Retries and idempotency, Rate limiting, Legal and compliance, Scaling. The ".NET specifics" list is at :43. |
| AC3 THREAT_NOTES names exactly three risks, each with today and production | PASS | THREAT_NOTES.md:6, :15, :22. Each has a "Today" bullet and a "Production" bullet. The identity-header line is at :3. |
| AC4 README has Trust boundary and Scope and time | PASS | README.md:45-51 and :53-58. The "Time spent" line at :58 is an owner TODO, which is allowed. |
| AC5 AI_USAGE contains only owner-provided facts | FAIL | AI_USAGE.md is still a template. It has the "Template. Fill from your own log" banner (:3) and TODOs at :6, :23-24, :27, :30 and :33. |
| AC6 every file is under about 80 lines | PASS | README 58, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 38 (counted from my reads). PRODUCTION_DESIGN.md is 85 lines and is outside AC6 per the ticket log. |

## Scope
- docs/PRODUCTION_DESIGN.md is a fifth file. It was approved by the owner as a change request (log 21:46). I read it in full. Every section is marked as a proposal, and it states that nothing in it exists in the code. It invents no prices, limits or model names. It says T-013 CI is not built.
- No code changes.
- The edits to the T-011 and T-012 tickets are hook-driven log lines.

## Invariants
- No code was touched.
- Honesty about stretch work holds. README.md:16 and :55-56, PRODUCTION_NOTES.md:26 and THREAT_NOTES.md:28 say that idempotency, the CLI, CI and the hash chain are not built.

## Findings
- [MUST] AI_USAGE.md:3-33 — AC5 is not met. The template banner and the TODOs are still there. The owner must supply the facts and then remove the banner.
- [MUST] README.md:25 — the real captured request/response is missing. AC1 and `.claude/rules/docs.md` require it. The owner should run the API and paste the output.
- [SHOULD] README.md:58 — "Time spent" is still a TODO (owner).
- [SHOULD] README.md:55 and PRODUCTION_NOTES.md:26 — "`Idempotency-Key` is read but unused" is not fully verified. ApiTests.IdempotencyKeyHeader_IsPassedToCore and AuditHashesTests.IdempotencyKeyHash_IsSha256Hex exist. The key may be hashed into audit events. I could not read the source, because Grep and Glob were not available and shell commands other than build and test were blocked. Re-check the wording, for example "not used for deduplication".
- [NIT] README.md:16 — `.claude/rules/docs.md` asks for a CLI demo command. It is a stretch item and the README says so.
- Verified by me via `dotnet test --list-tests`: all nine test names cited in THREAT_NOTES.md exist. They are ManipulatedModelSaysLow_StillBlocked, UnknownField_Rejected, MaliciousSnippet_IsFlagged, TenantA_NeverReturnsTenantBDocuments, CrossTenantVendor_SameAsUnknown404, CrossTenantCitation_Rejected, SelfApproval_Invalid, OtherTenantOrUnknownApprover_SameReason and AttemptIsWrittenBeforeTheHandlerRuns.

VERDICT: FAIL
