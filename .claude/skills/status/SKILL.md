---
name: status
description: Show the ticket board (core and stretch), latest log entries and review verdicts, git state and AI activity stats. Read-only. Usage /status
disable-model-invocation: true
allowed-tools: Read, Grep, Glob, Bash(git status *), Bash(git log *)
---
Read-only. Change nothing.

1. Ticket board from `docs/tickets/T-*.md`, core first, then stretch:
   | ID | Tier | Title | Status | Latest review | Last log entry |
   "Latest review" = verdict of the newest `docs/reviews/<ID>-review-*.md`. "Last log entry" = the last line of the
   ticket's `## Log`, shortened to ~60 characters.
2. Next actions, in order:
   - a ticket `in_review` without a review → "/review T-0NN"
   - a review with VERDICT: PASS on an `in_review` ticket → "Owner: set done, then /handoff T-0NN"
   - otherwise the first `approved` core ticket whose dependencies are `done` → "/ticket T-0NN"
   - all core done → "Owner: tag core-complete; run T-014" or the first approved stretch ticket
3. Time box: from the ticket logs, the first `in_progress` time on any ticket → now; flag if past 60 minutes and
   `timebox-1h` is not tagged (tags show in `git log --decorate --oneline -30`).
4. Git: `git status --porcelain` (count by folder) and `git log --oneline -5`.
5. AI activity from `.claude/logs/tool-log.jsonl` (if present): tool calls by agent, blocked attempts grouped by hook
   and reason, reviews finished with verdicts. These numbers are source material for AI_USAGE.md.
Keep the whole answer under 45 lines.
