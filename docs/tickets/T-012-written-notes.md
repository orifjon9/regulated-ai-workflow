---
id: T-012
title: README, production notes, threat notes, AI usage
status: done
tier: core
depends_on: [T-011]
spec: ["Brief: required written notes, evaluation rubric", "SPEC §10", ".claude/rules/docs.md"]
estimate: 10m
---
## Goal
The four required written deliverables, short and factual, and honest about what was built within the time box.

## In scope
- `README.md`: what it is; prerequisites (.NET 10 SDK); `dotnet test`; run the API; one real request/response
  captured from the running API; scenario table; project layout; a 5-line **Trust boundary** section linking to
  `docs/ARCHITECTURE.md`; a **Scope and time** section: what is in the core build, what is stretch, time spent (owner).
- `PRODUCTION_NOTES.md`: auth, tenant isolation, audit storage, observability, retries/idempotency, rate limiting,
  legal/compliance (the brief's list) **plus scaling** (the rubric), and a short ".NET specifics" list.
- `THREAT_NOTES.md`: top 3 risks with mitigation today and in production; one line on identity headers being a
  stand-in for real auth.
- `AI_USAGE.md`: wording help only; content from the owner's log and the ticket logs (owner supplies it in the plan step).

## Out of scope
- Inventing AI_USAGE content. Marketing language. Describing stretch features as built when they aren't.

## Acceptance criteria
- [ ] AC1 — a reviewer can run everything with the README commands on a fresh clone.
- [ ] AC2 — PRODUCTION_NOTES covers all eight topics (seven from the brief + scaling), in bullets.
- [ ] AC3 — THREAT_NOTES names exactly three risks, each with "today" and "production" mitigations.
- [ ] AC4 — README has the Trust boundary section and the Scope and time section.
- [ ] AC5 — AI_USAGE contains only facts the owner provided: tools, useful prompts, what AI got wrong, what was changed manually.
- [ ] AC6 — every file is under ~80 lines.

## Tests
- Owner runs the README commands on a fresh clone → AC1
- Reading against the brief and rubric → AC2–AC6

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
- 2026-12-09 21:23 · owner · status draft → approved (detected)
- 2026-12-09 21:27 · claude · status approved → in_progress
- 2026-12-09 21:27 · claude · plan approved by owner: README.md, PRODUCTION_NOTES.md, THREAT_NOTES.md (new), AI_USAGE.md (edit, owner-supplied facts only); AC1 README commands run by me and by owner on fresh clone, AC2-AC4 reading against headings, AC5 owner facts only, AC6 wc -l; owner chose placeholders for the captured request/response, time spent and AI_USAGE facts; risks: CLI (T-010) and idempotency (T-007) not built, stated as not built; 80-line cap
- 2026-12-09 21:28 · claude · decision: AI_USAGE.md left unchanged (its TODOs are the owner's facts); README placeholders for the captured response and time spent are marked TODO (owner). README lists the CLI demo as not built although docs.md asks for it, because T-010 is stretch
- 2026-12-09 21:28 · claude · ready for review: AC1 ✓ build 0 warnings, dotnet test 197 passed; fresh-clone run is the owner's · AC2 ✓ PRODUCTION_NOTES eight topics + .NET specifics · AC3 ✓ THREAT_NOTES three risks with today and production, test names checked to exist · AC4 ✓ README Trust boundary and Scope and time · AC5 open: AI_USAGE.md still has owner TODOs · AC6 ✓ README 58, PRODUCTION 46, THREAT 28, AI_USAGE 38 lines · open: owner fills the captured response, time spent and AI_USAGE facts
- 2026-12-09 21:28 · claude · status in_progress → in_review; activity since in_progress: 5 edits across 4 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 21:46 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 21:46 · claude · status changes_requested → in_progress
- 2026-12-09 21:46 · claude · plan approved by owner (owner change request, no review report): docs/PRODUCTION_DESIGN.md new (8 sections + async diagram, <=150 lines, outside AC6; fifth file is an owner-approved scope extension); one link line each in PRODUCTION_NOTES.md and README.md; AC1 build/test green, AC2 eight topics kept, AC6 line counts logged; risks: proposal not built code, no invented prices/limits/model names
- 2026-12-09 21:47 · claude · ready for review (change request): docs/PRODUCTION_DESIGN.md added (85 lines, 8 sections, one Mermaid async diagram, every section marked as proposal) · link lines added to PRODUCTION_NOTES.md and README.md · AC1 ✓ build 0 warnings, 197 tests passed · AC2 ✓ eight topics kept · AC6 ✓ README 58, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 38 (design doc is outside AC6) · open: AC5 (AI_USAGE facts), README captured response and time spent are owner TODOs; markdown-lint style warnings in README (blank lines around headings) left as is
- 2026-12-09 21:47 · claude · status in_progress → in_review; activity since in_progress: 5 edits across 4 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 21:52 · ticket-reviewer · review 1: VERDICT FAIL (docs/reviews/T-012-review-1.md)
- 2026-12-09 21:55 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 21:56 · claude · status changes_requested → in_progress
- 2026-12-09 21:56 · claude · plan approved by owner (review 1 fixes): owner chose to leave the TODOs for now, so only the SHOULD "verify claims" is done; AC5 (AI_USAGE facts), README captured response and time spent stay open as owner items; risks: those findings fail again until the owner fills them
- 2026-12-09 21:56 · claude · verified claims: all 8 test names cited in THREAT_NOTES.md exist in tests/, plus AttemptIsWrittenBeforeTheHandlerRuns; IdempotencyKey appears in src only as the WorkflowRequest field with StringLength(128) (Records.cs:37); Orchestrator and API never read it beyond passing it through, so "read but unused" is accurate
- 2026-12-09 21:56 · claude · ready for review: AC1 open (README captured response TODO, owner) · AC2 ✓ · AC3 ✓ · AC4 ✓ (time spent TODO, owner) · AC5 open (AI_USAGE TODOs, owner) · AC6 ✓ · build 0 warnings, 197 tests as before (no code changed) · open: the three owner TODOs, which will fail AC1 and AC5 until filled
- 2026-12-09 21:56 · claude · status in_progress → in_review; activity since in_progress: 1 edits across 1 files, 3 shell commands, 0 blocked attempts
- 2026-12-09 21:57 · ticket-reviewer · review 2: VERDICT FAIL (docs/reviews/T-012-review-2.md)
- 2026-12-09 21:58 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 21:58 · claude · status changes_requested → in_progress
- 2026-12-09 21:59 · claude · plan approved by owner (review 2 fixes): README.md and PRODUCTION_NOTES.md idempotency wording only; owner chose to leave the README response, time spent and AI_USAGE TODOs; risks: AC1 and AC5 stay open
- 2026-12-09 21:59 · claude · idempotency wording changed to "accepted and length-checked, but not used for deduplication" in README.md:55 and PRODUCTION_NOTES.md:26 (source checked in round 1: orchestrator and API never read the key). README 58 and PRODUCTION_NOTES 47 lines, still under 80
- 2026-12-09 21:59 · claude · ready for review: AC1 open (README captured response TODO) · AC2 ✓ · AC3 ✓ · AC4 ✓ (time spent TODO) · AC5 open (AI_USAGE TODOs) · AC6 ✓ · no code changed, build and 197 tests as before · open: the three owner TODOs
- 2026-12-09 21:59 · claude · status in_progress → in_review; activity since in_progress: 3 edits across 3 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 22:01 · ticket-reviewer · review 3: VERDICT FAIL (docs/reviews/T-012-review-3.md)
- 2026-12-09 22:02 · ticket-reviewer · review 4: VERDICT FAIL (docs/reviews/T-012-review-4.md)
- 2026-12-09 22:05 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 22:06 · claude · status changes_requested → in_progress
- 2026-12-09 22:07 · claude · decision: AI_USAGE numbers counted from .claude/logs/tool-log.jsonl events (512 tool, 51 blocked, 23 review_finished at the time) and from the VERDICT lines in docs/reviews; the "got wrong" and "changed manually" lists come from ticket logs, review reports and the owner's messages. I first wrote a reason for the extra time in the README that the owner had not given, and removed it before finishing
- 2026-12-09 22:07 · claude · ready for review: AC1 ✓ README has the owner-captured response (abridged, labelled) and valid commands; fresh-clone run is the owner's · AC2 ✓ · AC3 ✓ · AC4 ✓ time spent 2 hours (owner) · AC5 ✓ banner and TODOs replaced, no TODO left in any of the four files (grep) · AC6 ✓ README 77, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 52 · no code changed, build and 197 tests as before · open: owner to confirm the AI_USAGE lists, fresh-clone run
- 2026-12-09 22:06 · claude · plan approved by owner (review 4 fixes): README.md (abridged captured response, time spent 2 hours), AI_USAGE.md (banner and TODOs replaced from logs, review reports and owner messages); owner supplied the real scenario 1 response (captured 2026-12-10) and the time; risks: abridged response must keep real field values, blocked-attempt count left to /status, fresh-clone run stays the owner's
- 2026-12-09 22:07 · claude · status in_progress → in_review; activity since in_progress: 7 edits across 3 files, 4 shell commands, 0 blocked attempts
- 2026-12-09 22:07 · ticket-reviewer · review 5: VERDICT FAIL (docs/reviews/T-012-review-5.md)
- 2026-12-09 22:11 · ticket-reviewer · review 6: VERDICT FAIL (docs/reviews/T-012-review-6.md)
- 2026-12-09 22:13 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 22:13 · claude · status changes_requested → in_progress
- 2026-12-09 22:13 · claude · plan approved by owner (review 5 and 6 fixes): AI_USAGE.md (delete the "final wording of the production and threat notes" line, mark the counts "as of 2026-12-10"), README.md (wrap the long stretch line), re-grep the nine test names; owner confirmed all other AI_USAGE.md content line by line in chat; risks: none beyond the counts going stale
- 2026-12-09 22:13 · claude · owner confirmation for AC5 (owner message after review 6): "Confirmed all, delete the last row". This covers the tool and model line, the Claude chat line, the counts, the three prompts, the six "got wrong" items and the "changed manually" items in AI_USAGE.md; the "did not delegate the final wording of the production and threat notes" line was deleted at the owner's request because Claude drafted those notes
- 2026-12-09 22:13 · claude · changes made: AI_USAGE.md line deleted and counts marked "as of 2026-12-10" (50 lines); README.md long stretch line wrapped (78 lines); all nine test names cited in THREAT_NOTES.md re-checked and found in tests/; no TODO or Template left in README.md or AI_USAGE.md. Capture date 2026-12-10 matches the Date header of the response the owner pasted
- 2026-12-09 22:13 · claude · ready for review: AC1 ✓ commands valid, owner-captured response in README; fresh-clone run is the owner's · AC2 ✓ · AC3 ✓ · AC4 ✓ · AC5 ✓ owner confirmed the content in chat (logged above) · AC6 ✓ README 78, PRODUCTION_NOTES 47, THREAT_NOTES 28, AI_USAGE 50 · no code changed, build and 197 tests as before · open: fresh-clone run (owner); markdown-lint style warnings left
- 2026-12-09 22:13 · claude · status in_progress → in_review; activity since in_progress: 5 edits across 3 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 22:14 · ticket-reviewer · review 7: VERDICT PASS (docs/reviews/T-012-review-7.md)
- 2026-12-09 22:15 · owner · status in_review → done (detected)
- 2026-12-09 22:29 · owner · committed 9389e4f "docs: add README, production and threat notes, AI usage and production design"
