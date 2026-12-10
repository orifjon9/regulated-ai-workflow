---
id: T-017
title: Neutral wording for a public repository
status: done
tier: stretch
depends_on: [T-014]
spec: ["docs/SPEC.md §10", ".claude/rules/docs.md"]
estimate: 10m
---
## Goal
The files Claude may edit no longer name or point to a hiring exercise, so the repository reads as a normal portfolio project. No behaviour changes.

## In scope
- `README.md`: reword the time-spent line so it does not mention a time box or "the brief".
- `AI_USAGE.md`: reword "the brief" as "the requirements".
- `docs/ENGINEERING_GUIDE.md`: neutral wording for "in the interview", "interview day" and the time-box lines (asks for permission first).
- A list of the owner-only edits (below) with exact replacement wording, supplied in the plan for the owner to apply.

## Out of scope
- Code, tests and requirements.
- Files Claude cannot edit: `CLAUDE.md`, `docs/SPEC.md`, `docs/DECISIONS.md`, `docs/ARCHITECTURE.md`, `.claude/**` (the owner edits these, or uses `/spec-change`).
- Frozen history: ticket bodies and logs, and `docs/reviews/**`. Their old wording stays.
- Rewriting git history (a git write; the owner decides).

## Acceptance criteria
- [ ] AC1 — `README.md`, `AI_USAGE.md` and `docs/ENGINEERING_GUIDE.md` have no match for `interview|take-home|rubric|the brief|time box` (grep output in the log).
- [ ] AC2 — the log lists every owner-only edit with file, line, old text and replacement wording (the owner applies them separately, outside this ticket).
- [ ] AC3 — `dotnet build` and `dotnet test` still pass; no code changed.

## Tests
- Command output (grep) pasted in the log → AC1
- The wording table in the log (lines 50-53 of the log) → AC2
- `dotnet test` count recorded → AC3

## Log
- 2026-12-09 22:45 · claude · drafted at the owner's request to neutralise interview-specific wording before the repo goes public
- 2026-12-09 22:42 · claude · ticket created (draft)
- 2026-12-09 22:43 · owner · status draft → approved (detected)
- 2026-12-09 22:44 · claude · status approved → in_progress
- 2026-12-09 22:44 · claude · plan approved by owner: README.md:78, AI_USAGE.md:5 and :10, docs/ENGINEERING_GUIDE.md lines 82, 90, 112, 148, 229 reworded; owner-only edits (CLAUDE.md, docs/SPEC.md, docs/DECISIONS.md, three .claude/ files) listed in the plan table for the owner; AC1 grep, AC2 owner confirms, AC3 build and tests; risks: frozen tickets and reviews and git history keep the old wording, /status skill text in .claude/ may still say "time box"
- 2026-12-09 22:44 · claude · deviation: ENGINEERING_GUIDE.md:90 heading became "Time limit" (the plan kept "Time box", but AC1's grep lists `time box`); lines 82, 90, 112, 148, 229 in the guide, README.md:78 and AI_USAGE.md:5 and :10 reworded as planned
- 2026-12-09 22:44 · claude · AC1 evidence: `grep -n -i -E "interview|take-home|rubric|the brief|brief's|time box|time-box|litera" README.md AI_USAGE.md docs/ENGINEERING_GUIDE.md` printed nothing (exit 1)
- 2026-12-09 22:44 · claude · AC2 owner-only edits for the owner to apply (not done by Claude): CLAUDE.md:4 (take-home sentence → "A small regulated-workflow engine demo. A tiny but serious slice:"), CLAUDE.md:89 ("The brief's time box" and "cover the brief" → "The time box" and "cover the requirements"), docs/SPEC.md lines 3, 4, 11, 15, 16, 30, 37 and 299, docs/DECISIONS.md lines 33, 39, 65, 79, 83, 91, 93 ("the brief" → "the requirements"), .claude/rules/tickets.md:68, .claude/agents/ticket-planner.md:23, .claude/skills/plan-tickets/SKILL.md:21. Frozen: docs/tickets/ and docs/reviews/ wording, and git history
- 2026-12-09 22:44 · claude · ready for review: AC1 ✓ grep output above · AC2 open (owner applies and confirms the owner-only edits) · AC3 ✓ build 0 warnings, 197 tests passed, no code changed · open: owner-only edits, the "time box" wording in the /status skill (.claude/), frozen tickets and reviews, git history
- 2026-12-09 22:44 · claude · status in_progress → in_review; activity since in_progress: 11 edits across 4 files, 3 shell commands, 0 blocked attempts
- 2026-12-09 22:47 · ticket-reviewer · review 1: VERDICT FAIL (docs/reviews/T-017-review-1.md)
- 2026-12-09 22:48 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 22:49 · claude · status changes_requested → in_progress
- 2026-12-09 22:49 · claude · plan approved by owner (review 1 fixes): append the exact wording table for the owner-only edits (the SHOULD); the owner confirmation (the MUST) is the owner's and is not claimed; risks: AC2 stays open until the owner applies the edits and the re-run grep is clean
- 2026-12-09 22:49 · claude · AC2 wording table, owner-only edits (file:line, old → new): CLAUDE.md:4 "A take-home exercise for a Senior Software Engineer role. A tiny but serious workflow slice:" → "A small regulated-workflow engine demo. A tiny but serious workflow slice:" · CLAUDE.md:89 "The brief's time box is 30 minutes" → "The time box is 30 minutes" · CLAUDE.md:89-90 "cover the" / "brief;" → "cover the" / "requirements;"
- 2026-12-09 22:49 · claude · AC2 wording table, docs/SPEC.md: :3 `Source: the "Senior Take-Home Exercise — Regulated AI Action Workflow Engine" brief.` → "Source: the project requirements." · :4 "This file turns the brief into concrete, buildable requirements. Where the brief is silent," → "This file turns the requirements into concrete, buildable detail. Where they are silent," · :11-12 "The brief's time box is 30 minutes" → "The time box is 30 minutes", and "(everything the" / "brief requires)" → "(everything the" / "requirements ask for)" · :15 "the brief's `runWorkflow`" → "the original `runWorkflow`" · :16 "the brief's method names" → "the original method names" · :30 "The brief only asks to explain it." → "The requirements only ask to explain it." · :36-37 "that is the live" / "interview change." → "that is a later" / "scope change." · :299 "legal/compliance (the brief) plus scaling (the rubric)" → "legal/compliance (required) plus scaling"
- 2026-12-09 22:49 · claude · AC2 wording table, docs/DECISIONS.md: :33 "the brief's signature passes it" → "the original signature passes it" · :39 "The brief requires blocking `high`" → "The requirements ask for blocking `high`" · :65 "The brief allows in-memory." → "The requirements allow in-memory." · :79 "the brief's signature has no vendor field" → "the original signature has no vendor field" · :83 "than the brief's signature" → "than the original signature" · :91-92 "the brief's time box is 30 minutes" → "the time box is 30 minutes", and "judgment being assessed." → "judgment shown in the work." · :93 "(everything the brief requires)" → "(everything the requirements ask for)"
- 2026-12-09 22:49 · claude · AC2 wording table, .claude/: rules/tickets.md:68, agents/ticket-planner.md:23 "what the brief requires" → "what the requirements ask for" · skills/plan-tickets/SKILL.md:21 "if the brief requires it" → "if the requirements ask for it". Grep of those six files at 22:49 still matches 8 (SPEC), 8 (DECISIONS), 2 (CLAUDE.md), 1 each (three .claude files): the owner has not applied them yet
- 2026-12-09 22:49 · claude · ready for review: AC1 ✓ (unchanged) · AC2 open: exact wording table logged above; owner still has to apply the edits and log an `- owner · …` confirmation, then Claude re-runs the grep · AC3 ✓ no code changed, build and 197 tests as before · open: the owner-only edits
- 2026-12-09 22:49 · claude · status in_progress → in_review; activity since in_progress: 1 edits across 1 files, 1 shell commands, 0 blocked attempts
- 2026-12-09 22:50 · ticket-reviewer · review 2: VERDICT FAIL (docs/reviews/T-017-review-2.md)
- 2026-12-09 22:51 · owner · applied the owner-only wording edits from T-017
- 2026-12-09 22:51 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 22:52 · owner · status changes_requested → draft (via /ticket)
- 2026-12-09 22:54 · claude · amended AC2 and its test line after the owner reopened the ticket: AC2 now needs only the logged wording table (file, line, old text, replacement); the owner applies the edits to CLAUDE.md, SPEC, DECISIONS and the three .claude/ files separately. Reason: reviews 1 and 2 failed AC2 on the owner confirmation, and a grep at 22:51 and later still found the old wording in those six files. AC1 and AC3 unchanged
- 2026-12-09 22:55 · owner · status draft → approved (detected)
- 2026-12-09 22:55 · claude · status approved → in_progress
- 2026-12-09 22:55 · claude · plan approved by owner (amended ticket): log lines only; AC1 grep re-run, AC2 points to the wording table already in this log, AC3 build and tests; risks: the six owner-only files still carry the old wording, which the amended AC2 no longer requires changed
- 2026-12-09 22:55 · claude · AC1 evidence: `grep -n -i -E "interview|take-home|rubric|the brief|brief's|time box|time-box|litera" README.md AI_USAGE.md docs/ENGINEERING_GUIDE.md` printed nothing (exit 1)
- 2026-12-09 22:55 · claude · AC2 evidence: the per-line wording table (file, line, old text, new text) is in the entries starting "AC2 wording table, owner-only edits", "AC2 wording table, docs/SPEC.md", "AC2 wording table, docs/DECISIONS.md" and "AC2 wording table, .claude/" above; it covers CLAUDE.md, docs/SPEC.md, docs/DECISIONS.md, .claude/rules/tickets.md, .claude/agents/ticket-planner.md and .claude/skills/plan-tickets/SKILL.md. State at this time: those six files are not edited (grep counts: CLAUDE.md 2, SPEC 8, DECISIONS 8, one each in the three .claude files)
- 2026-12-09 22:55 · claude · AC3 evidence: dotnet build 0 warnings, 0 errors; dotnet test 197 passed; no code changed
- 2026-12-09 22:55 · claude · ready for review: AC1 ✓ grep above · AC2 ✓ wording table logged (amended AC) · AC3 ✓ 197 tests passing · open: the owner has not applied the owner-only edits; frozen tickets, reviews and git history keep the old wording
- 2026-12-09 22:55 · claude · status in_progress → in_review; activity since in_progress: 1 edits across 1 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 22:56 · ticket-reviewer · review 3: VERDICT PASS (docs/reviews/T-017-review-3.md)
- 2026-12-09 22:57 · owner · status in_review → done (detected)
- 2026-12-09 22:58 · owner · committed 9e7c9b7 "docs: neutral wording for a public repository"
