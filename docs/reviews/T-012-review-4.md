# T-012 review 4
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 run everything with README commands | FAIL | `dotnet build` and `dotnet test` run green here (197 passed). README.md:25 still says "TODO (owner): paste the real response captured from the running API". The ticket and docs.md require one real captured request/response. I could not run a fresh clone. |
| AC2 PRODUCTION_NOTES covers eight topics, bullets | PASS | PRODUCTION_NOTES.md has Auth (:6), Tenant isolation (:10), Audit storage (:14), Observability (:20), Retries and idempotency (:25), Rate limiting (:29), Legal and compliance (:33) and Scaling (:38), all as bullets. It also has a ".NET specifics" list (:43). |
| AC3 THREAT_NOTES exactly three risks, each with today and production | PASS | THREAT_NOTES.md has sections 1 to 3 (:6, :15, :22). Each has a "Today" and a "Production" bullet. The identity-header stand-in line is at :3. |
| AC4 README Trust boundary and Scope and time | FAIL | The Trust boundary section (README.md:45-51) is 5 bullets and links to ARCHITECTURE. The Scope and time section (:53-58) lists built and stretch work, but README.md:58 says "Time spent: TODO (owner)". The ticket requires the time spent. |
| AC5 AI_USAGE only owner-provided facts | FAIL | AI_USAGE.md:3 still has the "Template ... delete this note" banner. Placeholders remain at :6 (model), :23-24 (numbers), :27, :30 and :33 (prompts, what AI got wrong, what was changed manually). The criterion's required content (useful prompts, what AI got wrong, what was changed manually) is absent. |
| AC6 every file under ~80 lines | PASS | The Read tool showed README 58, PRODUCTION_NOTES 47, THREAT_NOTES 28 and AI_USAGE 38 lines. docs/PRODUCTION_DESIGN.md is outside AC6 per the log. |

## Scope
- docs/PRODUCTION_DESIGN.md is a fifth file. It is an owner-approved extension (ticket log 21:46) and I did not read it. The docs diff shows no code changes.
- Stretch features are described as not built (CLI, idempotency, CI, hash chain). This matches "no stretch described as built".
- docs.md asks for the CLI demo among the README commands. README.md:16 marks it not built because T-010 is stretch. This is a documented deviation and is acceptable.

## Invariants
- Documentation only. The wording is consistent with CLAUDE.md invariants 1-11 and the code state:
  - Idempotency is stated as not built (README.md:55, PRODUCTION_NOTES.md:26, THREAT_NOTES.md:28).
  - The audit-failure gap is disclosed (PRODUCTION_NOTES.md:17).
- No raw content or secrets appear in the notes.

## Findings
- [MUST] README.md:25 — the captured response is a TODO, but AC1 and docs.md require a real captured request/response → the owner runs the API, pastes the output and removes the TODO.
- [MUST] README.md:58 — time spent is a TODO, but AC4 requires it → the owner fills it in.
- [MUST] AI_USAGE.md:3,6,23-24,27,30,33 — template banner and TODOs remain, so AC5 is unmet → the owner supplies the facts. Claude must not invent them.
- [SHOULD] I could not verify that the nine test names cited in THREAT_NOTES.md exist. My search was blocked by the reviewer shell policy, and I did not work around it. The implementer's log claims they exist, which is unverified. → Grep the names in tests/ before approving.
- [NIT] I did not run a fresh-clone check of AC1. The ticket assigns this to the owner.

All three MUST findings are owner-supplied content that the owner chose to defer. No code defect was found.

VERDICT: FAIL
