# T-012 review 3
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 run everything with README commands | FAIL | README.md:11-14 commands are valid and build and test pass here (197/197). But README.md:25 still has "TODO (owner): paste the real response captured from the running API". docs.md requires one real captured request/response. Fresh-clone run by the owner is not evidenced. README.md:16 says the CLI demo is not built, so the "three commands" in docs.md are not all runnable (stretch T-010, acceptable and stated). |
| AC2 eight topics in bullets | PASS | PRODUCTION_NOTES.md:6-41 has Auth, Tenant isolation, Audit storage, Observability, Retries and idempotency, Rate limiting, Legal and compliance, Scaling, all as Today/Production bullets. ".NET specifics" at :43. |
| AC3 exactly three risks, today and production | PASS | THREAT_NOTES.md sections 1-3, each with "Today" and "Production" bullets. The identity-header stand-in line is at :3-4. Cited test names were not re-checked by me this round. The ticket log says they were checked in round 1. |
| AC4 Trust boundary and Scope and time | FAIL | Trust boundary is present (README.md:45-51, links ARCHITECTURE.md). The Scope and time section is present (:53-58) but "Time spent: TODO (owner)" at :58 is unfilled. The ticket requires the time spent. |
| AC5 AI_USAGE has only owner-provided facts | FAIL | AI_USAGE.md:3 still has the template note ("delete this note"). :6 "model: TODO". :23-24, :27, :30, :33 are all TODO. The required content (useful prompts, what AI got wrong, what was changed manually) is absent. |
| AC6 every file under ~80 lines | PASS | README 58, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 38 (read directly). PRODUCTION_DESIGN.md is outside the cap by owner approval (ticket log). |

## Scope
- docs/PRODUCTION_DESIGN.md is a fifth file. It is an owner-approved extension, recorded in the log. Link lines were added to README and PRODUCTION_NOTES. This is fine.
- No code changes. No stretch features are described as built (README.md:16, :55-56, PRODUCTION_NOTES.md:26).
- The idempotency wording ("accepted and length-checked, but not used for deduplication") matches the round-2 fix.

## Invariants
- Docs only. No code touched. The docs do not leak content. The trust-boundary statements match the CLAUDE.md invariants.

## Findings
- [MUST] README.md:25 — the captured response is a TODO → run the API, send scenario 1, paste the real response. (AC1)
- [MUST] README.md:58 — time spent is a TODO → the owner fills it in. (AC4)
- [MUST] AI_USAGE.md:3,6,23-24,27,30,33 — template note and TODOs remain → the owner supplies facts from the log. Claude must not invent them. (AC5)
- [SHOULD] No evidence of a fresh-clone run by the owner (AC1) → the owner runs the README commands and logs the result.
- [NIT] THREAT_NOTES.md:11,19,26 — test names not re-verified this round → spot-check with grep when convenient.

All three MUST findings are owner-only content. The previous two reviews raised the same items, and the owner chose to leave them. They block PASS.

VERDICT: FAIL
