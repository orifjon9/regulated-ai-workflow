---
name: handoff
description: Prepare a reviewed ticket for the owner to commit - summary, commit commands and a draft AI log line. Changes nothing. Usage /handoff T-004
argument-hint: "T-0NN"
disable-model-invocation: true
allowed-tools: Read, Grep, Glob, Bash(git status *), Bash(git diff *)
---
Ticket: $0

Change nothing. Prepare the handoff for the owner.

1. Read `docs/tickets/$0*.md` (including `## Log`) and the newest `docs/reviews/$0-review-*.md`.
   If the latest verdict is not PASS, say so and stop.
2. `git status --porcelain` — list the files that belong to this ticket, and flag any file that doesn't.
3. Give the owner:
   - a 3–5 line summary of what changed
   - the commands to run themselves, using Conventional Commits and the ticket ID:
     ```
     # set status: done in docs/tickets/$0-*.md first
     git add <files>
     git commit -m "<type>(<scope>): <summary>" -m "Ticket: $0. Review: docs/reviews/$0-review-N.md"
     ```
   - a reminder: the commit message must contain `Ticket: $0` so the hook records the commit in the ticket's log
   - a draft line for the owner's AI log, built from the ticket's `## Log` (plan, blocks, checks, review rounds),
     with the judgement columns left for the owner:
     `| $0 | <what was asked> | <what went to plan> | OWNER: what was wrong / changed | OWNER: time |`
Do not guess what the owner changed by hand.
