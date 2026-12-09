---
paths:
  - "docs/tickets/**"
---
# Ticket rules

## Format
```markdown
---
id: T-0NN
title: Short imperative title
status: draft
tier: core | stretch
depends_on: [T-0MM]
spec: ["SPEC §N", "CLAUDE.md invariant N"]
estimate: 10m
---
## Goal
One or two sentences: the outcome, not the steps.

## In scope
- …

## Out of scope
- …

## Acceptance criteria
- [ ] AC1 — observable and testable; names the test or command that proves it.

## Tests
- `ClassName.Method_Scenario_Expected` → AC1

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md
```

## Who may change what
| From → To | Who |
|---|---|
| (new) → draft, draft → draft | Claude (ticket-planner or main) |
| draft → approved | Owner |
| approved / changes_requested → in_progress | Claude, via /ticket, only if no other ticket is in_progress |
| in_progress → in_review | Claude, when build and tests are green |
| in_review → done / changes_requested | Owner, after reading the independent review |

The owner changes status either in the editor or with `/ticket T-0NN <status>` (handled by the `ticket-command`
hook before Claude sees it; `done` requires the latest review to be PASS). The write hook enforces this table. Once a ticket leaves `draft`, only its status line, checkboxes and new
`## Log` lines may change.

## The log
- `## Log` is the ticket's full history, from draft to commit. It is **append-only for everyone** (hook-enforced):
  never edit or delete an entry, only add lines at the end.
- Hooks add: status changes (yours as `claude`, the owner's as `owner … (detected)`), blocked attempts, end-of-turn
  build/test results, the activity summary at `in_review`, review verdicts, and commits mentioning the ticket ID.
- You add (write `- claude · …`; the hook adds the time):
  - when starting (`in_progress`): the approved plan in 2–4 lines — files, AC → test mapping, risks
  - decisions made during implementation that the ticket didn't settle, and why
  - deviations from the plan, and why
  - any blocked attempt: what you were trying to do (the hook records the block itself)
  - when finishing (`in_review`): AC → evidence summary, test count, open questions
  - when fixing after `changes_requested`: which review findings you addressed
- Keep entries short and factual. No question text, snippets or document content (safe logging applies here too).

## Good tickets
- One component or one adapter; about 5–15 minutes of AI-assisted work.
- Every acceptance criterion maps to at least one test or a command with visible output.
- Security-relevant criteria are explicit (e.g. "handler is NOT called", "no tenant-b document IDs").
- `tier: core` only for what the brief requires; everything else is `stretch`.
- No requirement that isn't in docs/SPEC.md. If one is needed, say so; the owner decides via /spec-change.
