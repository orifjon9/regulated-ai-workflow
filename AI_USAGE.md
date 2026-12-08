# AI usage

> Template. Fill from your own log (prep/AI_LOG.md) and `/status` numbers before submitting; delete this note.

## Tools
- Claude Code (model: TODO) in the terminal.
- Claude (chat) to turn the brief into `docs/SPEC.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md` and the
  ticket backlog before any code.

## How I kept control
- **Design and plan first, by me.** Spec, decisions and tickets with testable acceptance criteria, split into
  core (the brief) and stretch.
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
- Numbers from the tool log: TODO tool calls, TODO blocked attempts (examples: TODO), TODO reviews
  (TODO PASS / TODO FAIL first time).

## Useful prompts
- TODO: 2–3 real prompts that worked well.

## What AI got wrong
- TODO: real examples from the log and the review reports.

## What I changed manually
- TODO: real examples.

## What I did not delegate
- The security invariants, the approval rules and the ticket acceptance criteria.
- Approving tickets and deciding on review findings.
- The final wording of the production and threat notes.
