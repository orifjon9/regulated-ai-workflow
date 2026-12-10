# T-018 review 1
Build: pass, 0 errors | Tests: 246 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 CODEOWNERS | PASS | `.github/CODEOWNERS` line 2 `* @orifjon9` (default first, so later rules win); lines 5-8 name `/.github/`, `/.claude/`, `/CLAUDE.md`, `/docs/SPEC.md`. |
| AC2 SECURITY.md | PASS | `SECURITY.md` lines 8-11 give the private route (Security tab, Report a vulnerability). The only contact detail is the GitHub handle link (line 13). No email or phone. |
| AC3 REPO_PROTECTION.md | PASS | `docs/REPO_PROTECTION.md` section 1 covers PR, 1 approval, code owners, `build-and-test`, up to date, no force push, no deletion, owner-only bypass. Section 2 covers the three Actions settings, plus the token default. Section 3 covers private reporting, Dependabot alerts and secret scanning with push protection. Section 4 covers wiki, projects and discussions. Each section has a UI path. The check name matches job `build-and-test` at `.github/workflows/ci.yml:12`. Actions line 35 matches the two `uses:` entries. |
| AC4 owner applies settings and confirms refusals in the log | FAIL (not yet done) | The box is unchecked. The ticket log has no owner confirmation of applied settings or of the refused push and unapproved PR. This is an owner action I cannot verify. |

## Scope
- In scope and present: CODEOWNERS, SECURITY.md, REPO_PROTECTION.md, one README link (`README.md:88`).
- Extra beyond the ticket body: two ruleset settings (dismiss stale approvals, require approval of the most recent push), two verify checks, and an "Actions may not create or approve PRs" item. The first two are recorded in the log (2026-12-10 00:00). The third is not mentioned. This is small, consistent with the goal, and not an out-of-scope item.
- Out-of-scope items (SHA pinning, Dependabot updates, signed commits, CodeQL, changing GitHub settings) were not built.
- `docs/tickets/T-013-ci.md` shows a diff, but it is a hook/owner status change to done and a commit line, not Claude's work.
- No code changed.

## Invariants
No source code touched, so the CLAUDE.md security invariants are not affected. The docs hold no secrets, personal data or document content.

## Findings
- [MUST] `docs/tickets/T-018-repo-protection.md` AC4 — the owner has not applied the settings or logged the refused push and unapproved-PR merge. Apply the settings, run section 5, log the results, then re-review or approve.
- [NIT] `docs/REPO_PROTECTION.md:38` — the "Actions may not create or approve PRs" item was added without a ticket log mention. Add a log line.
- [NIT] `docs/REPO_PROTECTION.md:23-24` — owner bypass means a pull request needs no approval from the owner. Section 5 item 2 should say it is tested from a non-bypass account. It already says so in the preamble, so no change is needed.

AC1 to AC3 pass. The only blocker is the owner-confirmed AC4.

VERDICT: FAIL
