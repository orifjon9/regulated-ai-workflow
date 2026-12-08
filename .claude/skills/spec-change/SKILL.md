---
name: spec-change
description: Change the spec and decisions before changing code. Proposes edits, waits for approval, edits docs only. Usage /spec-change <what to change>
argument-hint: "<what to change>"
disable-model-invocation: true
---
Requested change: $ARGUMENTS

1. Find every place in `CLAUDE.md`, `docs/SPEC.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md` and
   `docs/tickets/` that this change touches.
2. Propose, then stop and wait for my OK:
   - before → after for each doc edit
   - a new decision entry for `docs/DECISIONS.md` (what, why, cost)
   - which tickets are affected: draft tickets you would update, and non-draft tickets that need the owner
     to move them back to draft or a new ticket
3. After my OK: edit the docs and draft tickets only. No code.
4. List what now needs implementing, as ticket IDs.
