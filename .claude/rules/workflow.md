# How we work (always loaded)

The owner drives. Claude plans, builds and reports; the owner approves, decides and commits.

## Ticket-first
- Nothing is built without a ticket in `docs/tickets/`. Tickets are written first, reviewed, and
  approved by the owner before any implementation starts.
- Lifecycle: `draft` → `approved` (owner) → `in_progress` (Claude, via /ticket) → `in_review` (Claude)
  → independent review (/review) → `done` or `changes_requested` (owner).
- Exactly one ticket is `in_progress` at a time. Never start the next ticket on your own.
- The ticket's scope and acceptance criteria are the contract. If they look wrong or incomplete,
  stop and say so; don't quietly widen or narrow them.
- **Core before stretch.** Don't start a `tier: stretch` ticket while any core ticket is not `done`.
- **Keep the ticket's `## Log` current.** It is the visible record of the work (append-only; see
  `.claude/rules/tickets.md` for what to log and when).

## Every ticket
1. Plan first (sessions start in plan mode): files to create or change, the test for each acceptance
   criterion, risks, questions. Wait for the owner's OK.
2. After the owner's OK: set `in_progress` and log the approved plan.
3. Build only that ticket's scope. Tests in the same ticket as the code. Log decisions and deviations as they happen.
4. `dotnet build` and `dotnet test` green (the Stop hook enforces it and logs the result).
5. Log the AC → evidence summary, set `in_review`, and report the same in chat. Suggest `/review T-xxx`.

## Owner-only actions
- Approving tickets, requesting changes, marking done.
- Every git write: add, commit, branch, switch, stash, reset, push. Your git is read-only.
  Use /handoff to prepare the commit commands for the owner.
- Adding packages, editing CLAUDE.md, docs/SPEC.md, docs/ARCHITECTURE.md, docs/DECISIONS.md, `.csproj`
  (Claude Code asks), and anything in `.claude/` (blocked).

## When blocked
If a hook or permission blocks you, don't try another route to the same result. Stop, say what you
were trying to do and why, and let the owner decide.

## Spec first
If the spec is unclear, contradicts itself, or you want behaviour it doesn't describe: stop and propose
a change with /spec-change. Never invent product behaviour.

## Don't
- Refactor, rename or "clean up" outside the current ticket.
- Weaken, skip or delete tests to get green.
- Add features, layers or packages the spec doesn't ask for. Small and sharp beats big.
