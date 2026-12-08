---
name: review-plan
description: Independent review of the ticket backlog against docs/SPEC.md before any implementation. Writes docs/reviews/plan-review-N.md. Usage /review-plan
disable-model-invocation: true
context: fork
agent: plan-reviewer
background: false
---
Review the ticket backlog in `docs/tickets/` against `docs/SPEC.md`. You did not write these tickets.

1. Read `CLAUDE.md`, `.claude/rules/tickets.md`, `docs/SPEC.md`, `docs/DECISIONS.md` and every ticket.
2. Coverage: map every SPEC requirement (§1–§10) and every row of the SPEC §9 test table to a ticket and
   acceptance criterion. List anything unmapped.
3. Quality of each ticket: acceptance criteria observable and testable? each mapped to a test or command?
   security criteria explicit (what must NOT happen)? scope small enough? out-of-scope stated?
4. Dependencies: order makes sense, no cycles, nothing depends on a later ticket.
5. Scope creep: anything planned that SPEC doesn't ask for, or that SPEC lists as out of scope
   (including pre-building `exportPrivilegedSummary`).
6. Write the report to `docs/reviews/plan-review-N.md` (N = next free number) in this shape:
   ```
   # Plan review N
   ## Coverage gaps
   ## Ticket findings
   [MUST|SHOULD|QUESTION] T-0NN — finding → suggested fix
   ## Dependency / scope findings
   VERDICT: PASS | CHANGES REQUESTED
   ```
7. Return the same report as your final message, ending with the VERDICT line.
