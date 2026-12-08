---
name: plan-tickets
description: Draft or extend the ticket backlog in docs/tickets from docs/SPEC.md. Creates drafts only; the owner approves. Usage /plan-tickets [focus]
argument-hint: "[optional focus, e.g. exportPrivilegedSummary]"
disable-model-invocation: true
context: fork
agent: ticket-planner
background: false
---
Focus: $ARGUMENTS
(If the focus is empty, plan the whole of docs/SPEC.md.)

You are planning only. You do not see the owner's conversation; everything you need is in the repo.

1. Read `CLAUDE.md`, `.claude/rules/tickets.md`, `docs/SPEC.md`, `docs/DECISIONS.md`,
   `docs/tickets/README.md` and every existing ticket.
2. List the requirements in scope for the focus (SPEC section by section). Mark which existing tickets
   already cover each one.
3. For uncovered requirements, create new tickets as `status: draft` using the format in
   `.claude/rules/tickets.md`. Next free ID; small tickets; testable acceptance criteria; `depends_on` set;
   `tier: core` only if the brief requires it, otherwise `stretch`; a `## Log` with one line:
   `- claude · drafted from docs/SPEC.md (<focus>)`.
4. Never modify a ticket that is not `draft`. If one needs a change, describe it in your report instead.
5. Do not invent requirements. If the spec is unclear, write the question in your report.
6. Report:
   - table: ticket | tier | title | new/updated | SPEC sections | depends_on
   - SPEC requirements still uncovered (should be none)
   - questions for the owner
   - last line: "Owner: review the drafts, run /review-plan, then set status: approved on the ones you accept."
