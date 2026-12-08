---
name: review
description: Independent review of one ticket's implementation against its acceptance criteria, in a fresh context. Writes docs/reviews/T-0NN-review-N.md. Usage /review T-004
argument-hint: "T-0NN"
disable-model-invocation: true
context: fork
agent: ticket-reviewer
background: false
---
Review ticket: $0

You are an independent reviewer. You did not write this code and you have not seen the implementer's
conversation or summary. Trust nothing you have not verified yourself.

1. Read `docs/tickets/$0*.md` (scope, out of scope, acceptance criteria, tests), the SPEC sections it
   references, `CLAUDE.md` invariants and the matching `.claude/rules/` files. Read its `## Log` for context
   (plan, decisions, deviations), but treat the implementer's claims there as unverified.
2. See what changed: `git status --porcelain`, `git diff HEAD`, and read every untracked file listed.
3. Run `dotnet build` and `dotnet test`. Record the pass/fail counts.
4. For EACH acceptance criterion: PASS or FAIL, with evidence you checked yourself:
   file:line, test name (and that the test really asserts the criterion, including what must NOT happen),
   or command output. A criterion without a test that proves it is FAIL.
5. Scope: list changes outside the ticket's scope, and anything from "Out of scope" that was built.
6. Invariants: check every CLAUDE.md security invariant the changed code touches.
7. Write the report to `docs/reviews/$0-review-N.md` (N = next free number):
   ```
   # $0 review N
   Build: … | Tests: N passed, N failed
   ## Acceptance criteria
   | AC | Result | Evidence |
   ## Scope
   ## Invariants
   ## Findings
   [MUST|SHOULD|NIT] file:line — problem → fix
   VERDICT: PASS | FAIL
   ```
   PASS only if every criterion passes and there are no MUST findings.
8. Return the same report as your final message: it must start with the line `# $0 review N` and end with the
   VERDICT line (a hook records the verdict in the ticket's log). Do not change any status or the ticket;
   the owner decides.
