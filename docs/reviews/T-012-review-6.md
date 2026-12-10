# T-012 review 6
Build: green (0 errors) | Tests: 197 passed, 0 failed

Tooling note: Grep/Glob were unavailable and the shell hook blocked `ls`/`git status`, so I did not run git commands or grep. I read the four files, the ticket and requests.http directly. I did not independently re-grep the test names cited in THREAT_NOTES.md.

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 fresh clone runs with README commands | PASS (provisional) | README.md:11-15 commands are valid. `dotnet build` and `dotnet test` ran green (197 passed). requests.http exists, starts at the same API command, and its scenario 1 matches README.md:20-22. The fresh-clone run is the owner's step and I did not do it. The README says the CLI demo is not built (README.md:16), and the ticket treats that as stretch. |
| AC2 PRODUCTION_NOTES covers 8 topics in bullets | PASS | PRODUCTION_NOTES.md:6-41 has Auth, Tenant isolation, Audit storage, Observability, Retries and idempotency, Rate limiting, Legal and compliance, Scaling. All are bullets. |
| AC3 THREAT_NOTES: exactly three risks, each with today and production | PASS | THREAT_NOTES.md:6, 15 and 22 are the only three risk headings. Each has "Today" and "Production" bullets. Lines 3-4 carry the identity-header stand-in note. |
| AC4 README has Trust boundary and Scope and time | PASS | README.md:64-70 (5 bullets plus a link to ARCHITECTURE.md) and README.md:72-77. Time spent is filled in. |
| AC5 AI_USAGE has only facts the owner provided | FAIL | The ticket log (line 69) says the content was written by Claude from the tool log, ticket logs and review reports, and that Claude first invented a reason in the README. Line 70 still lists "owner to confirm the AI_USAGE lists" as open, so nothing shows the owner supplied or confirmed these facts. docs/rules/docs.md says never to invent what the AI got wrong or what was changed manually. Specific unverifiable or contradicted items are under Findings. |
| AC6 each file under about 80 lines | PASS | README 77, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 52 (as read). |

## Scope
- docs/PRODUCTION_DESIGN.md is a fifth file. It was an owner-approved extension (log line 48) and is excluded from AC6 in the log. I did not review its content.
- Stretch features are described as not built (CLI, idempotency, CI, audit hash chain). This is honest and matches the "do not describe stretch as built" rule.
- No code changed.

## Invariants
No code is touched. The docs agree with the CLAUDE.md invariants. The idempotency wording (accepted and length-checked, not used for deduplication) is consistent with invariant 9 being unbuilt.

## Findings
- [MUST] AI_USAGE.md (whole file) — AC5 requires facts the owner provided. The content was derived by Claude from logs and not confirmed by the owner. Unverifiable or contradicted claims:
  - Line 4 says "in VS Code".
  - Lines 5-6 say Claude chat was used for SPEC, ARCHITECTURE and DECISIONS.
  - Lines 26-29 quote "Useful prompts" that no owner message supplies.
  - Lines 52-53 say the owner did not delegate "the final wording of the production and threat notes". The ticket log shows Claude wrote them.
  → The owner must confirm or edit each list, or remove what they did not provide. Then log that confirmation.
- [SHOULD] AI_USAGE.md:21-24 — The counts (512 calls, 51 blocked, 23 reviewer runs) were a snapshot from the tool log. They are stale now, because this review and review 5 add events, and the file's own T-012 "failed" entry will change. → Say "as of <date>" or drop the counts.
- [NIT] README.md:74 — The line is long, but the line count is fine.

VERDICT: FAIL
