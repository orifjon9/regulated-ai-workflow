# T-018 review 2
Build: pass, 0 warnings, 0 errors | Tests: 246 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 CODEOWNERS | PASS | `.github/CODEOWNERS:2` `* @orifjon9` (default first, last match wins); lines 5-8 name `/.github/`, `/.claude/`, `/CLAUDE.md`, `/docs/SPEC.md`. |
| AC2 SECURITY.md | PASS | `SECURITY.md:8-11` gives the private route (Security tab, Report a vulnerability). Only contact detail is the GitHub handle link (line 13). No email or phone. |
| AC3 REPO_PROTECTION.md | PASS | Section 1 (ruleset: PR, 1 approval, code owners, `build-and-test`, up to date, no force push, no deletion, owner-only bypass), section 2 (Actions), section 3 (code security), section 4 (features off). Each has a UI path. Check name matches job at `.github/workflows/ci.yml:12`; `uses:` entries match line 35 of the doc. |
| AC4 owner applies settings, confirms refused push and unapproved PR in the log | PASS (owner-attested) | Ticket log last line: "owner · settings applied; push to main refused; unapproved PR merge refused". This is the evidence the AC names. I cannot see GitHub settings, so I rely on the owner's entry. |

## Scope
- Present and in scope: CODEOWNERS, SECURITY.md, REPO_PROTECTION.md, README link.
- Small additions beyond the ticket body (dismiss stale approvals, approval of most recent push, Actions may not approve PRs). Consistent with the goal; the first two are logged, the third is not (NIT from review 1 still open).
- Out-of-scope items (SHA pinning, Dependabot updates, signed commits, CodeQL) not built. No code changed.
- `docs/tickets/T-013-ci.md` diff is a status/log change, not part of this work.

## Invariants
No source code touched; CLAUDE.md invariants unaffected. No secrets or personal data in the added files.

## Findings
- [NIT] `docs/tickets/T-018-repo-protection.md` log — the owner line is terse. It covers the two checks the AC requires, but not the two added verify checks (non-owner approval, stale approval). Optional: log them.
- [NIT] `docs/REPO_PROTECTION.md:38` — "Actions may not create or approve PRs" has no log mention (carried from review 1).
- [NIT] Ticket AC4 checkbox is still `[ ]`; the owner can tick it.

VERDICT: PASS
