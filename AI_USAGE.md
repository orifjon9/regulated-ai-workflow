# AI usage

## Tools
- Claude Code (Claude Sonnet 5.5) in VS Code.
- Claude (chat) to turn the requirements into `docs/SPEC.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md` and the
  ticket backlog before any code.

## How I kept control
- **Design and plan first, by me.** Spec, decisions and tickets with testable acceptance criteria, split into
  core (the requirements) and stretch.
  I approved each ticket myself; Claude cannot approve (a hook enforces it).
- **One ticket at a time.** Claude planned, I approved the plan, then it built and tested that ticket only.
  A hook blocks code changes unless exactly one ticket is in progress.
- **Independent review per ticket.** `/review` runs a separate reviewer agent in a fresh context that checks
  each acceptance criterion with its own evidence. Reports are in `docs/reviews/`.
- **Every ticket has a log.** `docs/tickets/T-0NN-*.md` → `## Log` shows the approved plan, decisions,
  blocked attempts, build/test results, review verdicts and the commit, in order.
- **I own git.** Claude's git access is read-only (allow-list hook); I made every commit.
- **Guardrails as code:** `.claude/settings.json` and `.claude/hooks/` (Core purity, safe logging, no skipped
  tests, package allow-list, build + tests before finishing).
- Numbers from `.claude/logs/tool-log.jsonl`, as of 2026-12-10: 512 tool calls, 51 blocked attempts (examples: package not on the
  allow-list, a shell file write, code edited before a ticket was `in_progress`, reviewer shell searches),
  23 reviewer runs. Of the 10 tickets reviewed so far, 7 passed their first review (T-001, T-002, T-003, T-004,
  T-006, T-008, T-009); T-005, T-011 and T-012 failed theirs.

## Useful prompts
- `/ticket T-0NN`, then "Approved, go with your defaults": Claude plans, I approve, then it builds that ticket only.
- "Amend AC3, keep the SPEC order": settled a ticket that contradicted the spec.
- "why failed? fix it": turned a failed review into a fix plan.

## What AI got wrong
- T-005: acceptance criterion 3 contradicted the SPEC gate order; the review failed three times before it passed.
- T-002 and T-008: assumed the two Abstractions packages were allow-listed; the hook blocked them (three times for
  the DI package).
- T-009: the first test run showed bad bodies answering 500 in Development and the two 404 bodies differing by
  `traceId`. Both were fixed in `Program.cs` without weakening a test.
- T-009: identity was checked after body validation. The T-009 review and `/check` found it, and T-011 fixed it.
- T-011: the first AC1 table missed three SPEC rows (question only, output shape, audit per attempt); reviews 1-3
  failed on it.
- T-011: edited code before setting the ticket to `in_progress`; the hook blocked both edits.

## What I changed manually
- Updated the package allow-list in the guard hook so the two Abstractions packages could be added.
- Amended the text of T-005 AC3 myself, because ticket bodies are frozen for Claude.
- Chose to keep the SPEC gate order, approved every ticket and plan, and made every commit.
- Ran `/review`, `/check` and `/handoff` myself and decided what to do with each finding.
- Captured the real scenario 1 response from the running API for the README.

## What I did not delegate
- The security invariants, the approval rules and the ticket acceptance criteria.
- Approving tickets and deciding on review findings.