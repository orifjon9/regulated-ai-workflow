# T-012 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 run everything with README commands | FAIL | `dotnet build` and `dotnet test` pass (run by me). README.md:19-25 still has "TODO (owner): paste the real response". The brief and `.claude/rules/docs.md` require one real captured request/response. The CLI demo is not built, so only two of the three commands exist (README.md:16). The fresh-clone run is the owner's and is not evidenced. |
| AC2 PRODUCTION_NOTES covers eight topics | PASS | PRODUCTION_NOTES.md:6-41 has Auth, Tenant isolation, Audit storage, Observability, Retries and idempotency, Rate limiting, Legal and compliance, Scaling, all as bullets. ".NET specifics" is at :43. |
| AC3 THREAT_NOTES names exactly three risks, each with today and production | PASS | THREAT_NOTES.md:6, :15, :22. Each has "Today" and "Production" bullets. The identity-header line is at :3. |
| AC4 README has Trust boundary and Scope and time | PASS | README.md:45-51 (5 bullets plus a link to ARCHITECTURE) and :53-58. Time spent is a TODO for the owner, which is allowed. |
| AC5 AI_USAGE contains only owner-provided facts | FAIL | AI_USAGE.md is unchanged. It still has the "Template. Fill from your own log" banner (:3) and TODOs at :6, :23-24, :27, :30, :33. It cannot be submitted as is. The ticket log admits this is open. |
| AC6 every file is under about 80 lines | PASS | README 58, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 38 (counted from my reads). docs/PRODUCTION_DESIGN.md is outside AC6 per the log. |

## Scope
- docs/PRODUCTION_DESIGN.md is a fifth file, approved by the owner as a change request (log 21:46). I did not read it, because the shell and Glob/Grep tools were blocked or unavailable to me in this session. It is not a Core scope item and counts as an extension.
- The edits to docs/tickets/T-011 and T-012 are hook-driven log edits.
- No code changes.

## Invariants
- No code was touched.
- Safe logging and "stretch described as built" check: README.md:16 and :55-56 and PRODUCTION_NOTES.md:26 state that idempotency, the CLI, CI and the hash chain are not built. This is honest.

## Findings
- [MUST] AI_USAGE.md:3-33 — AC5 is not met. The file is a template full of TODOs, with no owner facts. The owner must supply the tools, prompts, what the AI got wrong and what was changed manually. Then replace the TODOs and remove the banner.
- [MUST] README.md:25 — the captured real request/response is missing (AC1, docs rule). The owner should run the API and paste the output.
- [SHOULD] README.md:58 — "Time spent" is still a TODO. It is owner-only and required by AC4's intent.
- [SHOULD] THREAT_NOTES.md:11,19,26 and PRODUCTION_NOTES.md:4 — I could not verify that the named tests exist, or that `Idempotency-Key` is read but unused, or the contents of PRODUCTION_DESIGN.md. Every shell command except build and test was blocked, so these are unverified rather than found wrong. Re-check them with grep.
- [NIT] README.md:16 — docs.md requires a CLI demo command. That is a stretch item, and the README says so. Acceptable.

VERDICT: FAIL
