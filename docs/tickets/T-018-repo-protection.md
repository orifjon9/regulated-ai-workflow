---
id: T-018
title: Protect the public repository
status: done
tier: stretch
depends_on: [T-013]
spec: ["Rubric: production thinking", "CLAUDE.md working agreement: only the owner approves and commits"]
estimate: 10m
---
## Goal
Stretch 5. Nothing reaches `main`, and no workflow, rule or hook changes, without the owner's approval, now that the
repository is public. Repo files carry what a file can carry; the rest is an owner checklist for the GitHub settings.

## In scope
- `.github/CODEOWNERS`: the owner owns everything, with `.github/`, `.claude/`, `CLAUDE.md` and `docs/SPEC.md` listed
  explicitly so the intent is visible.
- `SECURITY.md`: how to report a vulnerability privately (private vulnerability reporting), and that this is a
  take-home exercise with fake data and no supported releases.
- `docs/REPO_PROTECTION.md`: the owner's checklist of GitHub settings, each with where to find it:
  - ruleset on `main`: pull request required, 1 approval, code owner review, required status check
    `build-and-test` (T-013), up to date before merge, no force push, no deletion, owner as the only bypass actor;
  - Actions: approval required for all outside contributors, default token read-only, GitHub-authored actions only;
  - code security: secret scanning and push protection, Dependabot alerts, private vulnerability reporting;
  - repository features not needed (wiki, projects, discussions) switched off.
- README: one link to the checklist.

## Out of scope
- Changing any GitHub setting (owner-only; Claude never edits repository settings).
- Pinning actions by SHA, Dependabot update PRs, signed commits, CodeQL.

## Acceptance criteria
- [x] AC1 — `.github/CODEOWNERS` exists, its default rule covers `*`, and it names `.github/`, `.claude/`, `CLAUDE.md` and `docs/SPEC.md`.
- [x] AC2 — `SECURITY.md` gives a private reporting route and contains no personal contact details beyond the GitHub handle.
- [x] AC3 — `docs/REPO_PROTECTION.md` lists every setting above with its path in the GitHub UI.
- [ ] AC4 — the owner applies the settings and confirms in the log; a push straight to `main` and a pull request without approval are both refused (owner confirms in the log).

## Tests
- File review → AC1, AC2, AC3
- Owner's attempt to push to `main` and to merge an unapproved pull request → AC4

## Log
- 2026-12-09 23:55 · claude · drafted from the owner's request to protect the public repo; needs the owner's GitHub handle for CODEOWNERS
- 2026-12-09 23:52 · claude · ticket created (draft)
- 2026-12-09 23:52 · claude · owner said "approved" in chat and gave the GitHub handle `orifjon9` for CODEOWNERS and SECURITY.md; the status line is still `draft`, and only the owner can change it, so nothing has been built
- 2026-12-09 23:56 · owner · status draft → approved (detected)
- 2026-12-09 23:57 · claude · plan approved by owner: .github/CODEOWNERS (`*` then /.github/, /.claude/, /CLAUDE.md, /docs/SPEC.md, all @orifjon9), SECURITY.md (private reporting route, handle only), docs/REPO_PROTECTION.md (settings checklist with UI paths and a verify section), README link; AC1-AC3 by reading and grepping the files, AC4 owner-confirmed in the log; risks: a hook may block .github/ or SECURITY.md writes; CODEOWNERS does nothing until the ruleset requires code owner review; the required check only appears in GitHub after one run; Claude changes no GitHub setting
- 2026-12-09 23:57 · claude · status approved → in_progress
- 2026-12-09 23:58 · claude · ready for review: AC1 ✓ .github/CODEOWNERS (grep: `*` default, then /.github/, /.claude/, /CLAUDE.md, /docs/SPEC.md, all @orifjon9) · AC2 ✓ SECURITY.md (private vulnerability reporting route; grep for @, mailto and long digit runs finds only the handle link) · AC3 ✓ docs/REPO_PROTECTION.md (ruleset, Actions, code security and features, each with a UI path, plus a verify section; 21 checkboxes) · AC4 open: owner applies the settings and logs the two refusals · 246 tests passing, 0 warnings, no code changed · open: CODEOWNERS does nothing until the ruleset requires code owner review; the `build-and-test` check can be added to the ruleset only after one run; README now links the checklist and SECURITY.md
- 2026-12-09 23:58 · claude · status in_progress → in_review; activity since in_progress: 8 edits across 5 files, 2 shell commands, 0 blocked attempts
- 2026-12-09 23:59 · owner · status in_review → changes_requested (via /ticket)
- 2026-12-09 23:59 · claude · status changes_requested → in_progress
- 2026-12-10 00:00 · claude · plan approved by owner (changes_requested, no review report; the fix list is the owner's chat request that only the owner's approval merges a pull request): docs/REPO_PROTECTION.md section 1 gains "dismiss stale approvals on new commits" and "require approval of the most recent reviewable push" plus a note that only the code owner's approval counts and no write collaborators are added; section 5 gains two verify checks; AC1 and AC2 files untouched, greps re-run; AC3 recount; risks: this extends the ticket's scope list by two settings (body is frozen, so only this log records it); "most recent reviewable push" means the last pusher cannot also be the approver
- 2026-12-10 00:00 · claude · ready for review (changes_requested round): fix ✓ section 1 of docs/REPO_PROTECTION.md now lists "dismiss stale approvals when new commits are pushed" and "require approval of the most recent reviewable push", with a note that only the code owner's approval counts and that no write collaborators are added; section 5 gains two verify checks (approval by anyone else does not merge; a new push removes the approval) · AC1 ✓ CODEOWNERS greps unchanged · AC2 ✓ SECURITY.md greps unchanged (only the handle link) · AC3 ✓ 25 checkboxes now, each section has its UI path · AC4 open: owner applies the settings and logs the refusals (now four checks) · 246 tests passing, 0 warnings, no code changed · open: scope list in the ticket body still shows the original settings (body is frozen), the two additions are recorded only here
- 2026-12-10 00:00 · claude · status in_progress → in_review; activity since in_progress: 4 edits across 2 files, 2 shell commands, 0 blocked attempts
- 2026-12-10 00:03 · ticket-reviewer · review 1: VERDICT FAIL (docs/reviews/T-018-review-1.md)
- - owner · settings applied; push to main refused; unapproved PR merge refused
- 2026-12-10 00:06 · ticket-reviewer · review 2: VERDICT PASS (docs/reviews/T-018-review-2.md)
- 2026-12-10 00:06 · owner · status in_review → done (detected)
- 2026-12-10 00:09 · owner · committed a6568c2 "docs(repo): add code owners, security policy and protection checklist"
