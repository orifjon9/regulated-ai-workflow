---
name: handoff
description: Prepare a reviewed ticket for the owner to commit - commit commands, a draft AI log line, and a plain-language explanation of what changed and why, written for a mid-level engineer. Changes nothing. Usage /handoff T-004
argument-hint: "T-0NN"
disable-model-invocation: true
allowed-tools: Read, Grep, Glob, Bash(git status *), Bash(git diff *), Bash(git log *)
---
Ticket: $0

Change nothing. Prepare the handoff for the owner.

## Gather
1. Read `docs/tickets/$0*.md` (goal, scope, acceptance criteria, `## Log`) and the newest
   `docs/reviews/$0-review-*.md`. If the latest verdict is not PASS, say so and stop.
   If the ticket's status is not `done` yet, remind the owner: `/ticket $0 done` first.
2. Read the SPEC sections, `docs/DECISIONS.md` entries and CLAUDE.md invariants the ticket references.
3. `git status --porcelain` and `git diff HEAD` — list the files that belong to this ticket, flag any that don't,
   and read the changed code so the explanation describes what the code actually does.

## Output, in this order

### 1. Commit
```
git add <files>
git commit -m "<type>(<scope>): <summary>" -m "<one sentence: why this change>" -m "Ticket: $0. Review: docs/reviews/$0-review-N.md"
```
Conventional Commits. `Ticket: $0` must be in the message so the hook records the commit in the ticket's log.

### 2. AI log line (for the owner's private log)
Built from the ticket's `## Log` (plan, blocks, checks, review rounds); judgement columns left for the owner:
`| $0 | <what was asked> | <what went to plan> | OWNER: what was wrong / changed | OWNER: time |`

### 3. Explanation of the change
Write this last, for a **mid-level software engineer who hasn't seen the ticket, the spec or this conversation**.
They should finish it understanding what changed, why, and how to check it. Use these headings:

- **The problem** — what was missing or risky before this ticket, in 2–3 sentences. Say who or what it affects
  (e.g. "a tenant could see another tenant's documents").
- **What we changed** — one line per file or component: what it is and what it does now. Group by
  Core / API / tests.
- **How it works** — walk through one real request or scenario step by step (e.g. "alice asks about vendor-x
  without an approver → …"). Name the classes and methods as they appear in the code.
- **Why this way** — the design choices and the reason for each, linking the decision or invariant it follows
  (e.g. "risk only goes up — D1"). Mention the simpler alternative and why it wasn't used, where there was one.
- **What it protects against** — the failure or attack this prevents, and how a test proves it (test names).
- **Limits and trade-offs** — what this does not handle yet, what is mocked or in-memory, what production would
  need (link PRODUCTION_NOTES or a stretch ticket if relevant).
- **How to verify** — the exact commands and what to look for (`dotnet test --filter …`, a request in
  `requests.http`, expected status and fields).
- **Review result** — verdict, review round, and any SHOULD/NIT findings left open and why.

Style:
- Plain, short sentences. Explain any security or domain term the first time (e.g. "idempotency key: an ID that
  makes a repeated request run only once").
- Concrete over abstract: real names, real scenarios, real test names. No marketing words.
- Only describe what the diff, the ticket, the log and the review show. If something isn't known, say so.
- About 30–50 lines.

Do not guess what the owner changed by hand.
