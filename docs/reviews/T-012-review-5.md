# T-012 review 5
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 run everything with README commands | PASS (with caveat) | `dotnet build` and `dotnet test` ran green here (197 passed). README.md:11-14 commands are valid. README.md:19-44 now holds a captured, labelled response; no TODO left. I could not run the API or a fresh clone (shell is read-only), so the captured values are unverified by me. Fresh-clone run is the owner's. |
| AC2 PRODUCTION_NOTES eight topics, bullets | PASS | PRODUCTION_NOTES.md: Auth :6, Tenant isolation :10, Audit storage :14, Observability :20, Retries and idempotency :25, Rate limiting :29, Legal and compliance :33, Scaling :38, plus .NET specifics :43. |
| AC3 THREAT_NOTES exactly three risks, today and production | PASS | THREAT_NOTES.md sections 1-3 (:6, :15, :22), each with Today and Production bullets; stand-in line at :3. |
| AC4 README Trust boundary and Scope and time | PASS | Trust boundary README.md:64-70 (5 bullets, links ARCHITECTURE). Scope and time :72-77 lists core, stretch and "Time spent: about 2 hours". |
| AC5 AI_USAGE only owner-provided facts | FAIL | TODOs and banner are gone, but the content was drafted by Claude from tool logs, ticket logs and review reports (ticket log 22:07), not supplied by the owner as AC5 and docs.md require. Several lines I cannot trace to any owner statement or log, and one conflicts with the record, see findings. |
| AC6 each file under ~80 lines | PASS | Read tool: README 77, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 52. |

## Scope
- docs/PRODUCTION_DESIGN.md is an owner-approved fifth file (ticket log 21:46); not read, outside AC6 per the log.
- No code changed. Stretch work is described as not built (README.md:16, :74). CLI missing from README commands is a documented deviation (T-010 is stretch).

## Invariants
- Documentation only. Wording is consistent with CLAUDE.md invariants; idempotency is stated as not built (README.md:74, PRODUCTION_NOTES.md:26, THREAT_NOTES.md:27-28). No question text or snippets beyond the abridged sample response.

## Findings
- [MUST] AI_USAGE.md:52 — "What I did not delegate: the final wording of the production and threat notes" conflicts with the ticket (Claude drafted PRODUCTION_NOTES.md and THREAT_NOTES.md) and has no owner source → owner confirms or deletes it.
- [MUST] AI_USAGE.md:4-6 (VS Code, Claude chat wrote SPEC/ARCHITECTURE/DECISIONS), :21-24 (tool-call, block and review counts, "7 of 10 passed first review"), :29 (prompt quotes), :43-47 (manual changes) — AC5 requires owner-provided facts. The ticket log says these came from logs and inference. I cannot verify them from the owner's own words → owner reads each line and confirms it, or Claude removes it. Note the implementer's log admits it first invented a reason in the README.
- [SHOULD] THREAT_NOTES.md:11,19,26 — I could not verify the nine cited test names exist; Grep and grep were blocked or unavailable for me. → run a search of tests/ before approving.
- [SHOULD] README.md:19-44 — captured response is not verifiable by me; log says captured 2026-12-10, which is after the other log dates (2026-12-09) → owner confirms the capture date and the values.
- [NIT] README.md:74 — line is long; wrap it.

VERDICT: FAIL
