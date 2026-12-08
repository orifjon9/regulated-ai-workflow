---
name: ticket
description: Plan and implement one approved ticket from docs/tickets, keep its Log current, then hand it to independent review. Usage /ticket T-004
argument-hint: "T-0NN"
disable-model-invocation: true
---
Ticket: $0

1. Open `docs/tickets/$0*.md`, including its `## Log`.
   - If its status is not `approved` or `changes_requested`, stop and tell me.
   - If another ticket is `in_progress`, stop and tell me.
   - If any `depends_on` ticket is not `done`, stop and tell me.
   - If it is `tier: stretch` and any core ticket is not `done`, stop and tell me.
   - If the status is `changes_requested`, also read the latest `docs/reviews/$0-review-*.md` and plan fixes for its
     findings only.
2. Read the SPEC sections and CLAUDE.md invariants the ticket references, plus the matching `.claude/rules/`.
3. **Plan, then stop.** Reply with:
   - files to create or change (one line each)
   - for each acceptance criterion: the test that will prove it
   - risks, and anything in the ticket that looks wrong or unclear
   Wait for my OK. (I will leave plan mode when I approve. You cannot write while in plan mode.)
4. After my OK, in ONE edit to the ticket: change the status line to `status: in_progress` and append to `## Log`:
   `- claude · plan approved by owner: <files>; <AC → test mapping in short>; risks: <…>`
5. Implement exactly the ticket's scope. Write the tests in the same pass.
   Append a `- claude · …` log line for any decision the ticket didn't settle, any deviation from the plan, and any
   blocked attempt (what you were trying to do).
6. Run `dotnet build` and `dotnet test`. Fix failures without weakening, skipping or deleting tests.
7. Tick the acceptance criteria that are truly met. In ONE edit: append
   `- claude · ready for review: AC1 ✓ <test> · AC2 ✓ <test> … · <N> tests passing · open: <…>`
   and set `status: in_review`.
8. Report the same in chat: each acceptance criterion → evidence, files changed, deviations, open questions.
   Last line: "Next: /review $0"

Never commit, never touch another ticket, never start the next one. Never edit existing log lines.
