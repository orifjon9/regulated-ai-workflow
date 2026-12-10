---
id: T-014
title: Submission readiness
status: done
tier: core
depends_on: [T-012]
spec: ["Brief: GitHub repository, private until the interview day"]
estimate: 5m
---
## Goal
The repository is clean, reproducible and ready to make public on interview day.

## In scope
- Claude verifies (read-only commands) and reports; the owner fixes anything git-related and flips visibility.
- Re-run whenever a stretch ticket is completed after the core.

## Out of scope
- Any git write by Claude. Changing code (open a ticket instead).

## Acceptance criteria
- [ ] AC1 — `git ls-files` shows no `prep/`, `.claude/logs/`, `.claude/settings.local.json`, `bin/` or `obj/`.
- [ ] AC2 — `git log -p | grep -iE "password|secret|apikey|BEGIN (RSA|EC|OPENSSH) PRIVATE"` finds nothing real.
- [ ] AC3 — every ticket in the README backlog is `done` or explicitly listed in README "Scope and time" as not built.
- [ ] AC4 — owner: fresh clone → `dotnet test` and the README run commands work; "Time spent" filled in.
- [ ] AC5 — owner: tags `core-complete` (and `timebox-1h` at the 1-hour mark, if taken); on interview day makes the repo public and opens it logged out to check.

## Tests
- Command output for AC1–AC3, pasted (key lines) in the log
- Owner confirmation for AC4–AC5, logged by the owner

## Log
- 2026-12-08 07:30 · claude · drafted from the brief's submission requirements
- 2026-12-09 22:29 · owner · status draft → approved (detected)
- 2026-12-09 22:34 · claude · status approved → in_progress
- 2026-12-09 22:34 · claude · plan approved by owner ("Finish T-014 first"): log lines only, no code or git writes; AC1 git ls-files pathspec check, AC2 git log -G search then inspect hits, AC3 compare ticket statuses with README Scope and time, AC4-AC5 owner; risks: .gitignore lacks prep/ and .claude/settings.local.json (neither exists), uncommitted ticket logs, test fixtures with the word secret
- 2026-12-09 22:34 · claude · AC1 evidence: `git ls-files -- prep .claude/logs .claude/settings.local.json '*/bin/*' '*/obj/*' 'bin/*' 'obj/*'` printed nothing (136 tracked files). Open (owner): .gitignore covers bin/, obj/, .claude/logs/ and .DS_Store but not prep/ or .claude/settings.local.json; neither exists today, so adding them is a precaution
- 2026-12-09 22:34 · claude · AC2 evidence: `git log --all -i -G"password|secret|apikey|BEGIN (RSA|EC|OPENSSH) PRIVATE" --oneline` listed 4 commits (9389e4f, 3034001, f51c3b4, ee2769b); `git grep` of the same pattern on each shows only: the word "secrets" in CLAUDE.md, guard-bash.mjs and doc text; the test fixtures "secret-internal-detail" and "boom-secret-message" (used to prove error text does not leak); and the AC2 line in this ticket. No password, key, token or private-key block. Not covered: uncommitted changes
- 2026-12-09 22:34 · claude · AC3 evidence: tickets T-001 to T-006, T-008, T-009, T-011, T-012 are done; T-007, T-010, T-013 and T-015 are draft and listed in README "Scope and time" as not built (README.md:74-76, and the CLI at :16); T-014 is this ticket
- 2026-12-09 22:34 · claude · ready for review: AC1 ✓ · AC2 ✓ · AC3 ✓ · AC4 open (owner: fresh clone, dotnet test and README run commands, time spent is filled in README) · AC5 open (owner: tag core-complete, make the repo public on interview day) · no code or git changes · open: .gitignore precaution, commit the pending ticket-log changes before tagging
- 2026-12-09 22:34 · claude · status in_progress → in_review; activity since in_progress: 2 edits across 1 files, 6 shell commands, 0 blocked attempts
- 2026-12-09 22:37 · ticket-reviewer · review 1: VERDICT PASS (docs/reviews/T-014-review-1.md)
- 2026-12-09 22:39 · owner · status in_review → done (detected)
- 2026-12-09 22:43 · owner · committed 356d285 "docs: record submission-readiness checks and draft the developer guide ticket"
