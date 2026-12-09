# Tickets

All work is planned here first, reviewed, and approved by the owner before implementation.
Format and transition rules: `.claude/rules/tickets.md` (enforced by `.claude/hooks/guard-writes.mjs`).

## Lifecycle
```
draft ──owner──▶ approved ──/ticket──▶ in_progress ──Claude──▶ in_review ──/review──▶ report
                     ▲                                                           │
                     └──────────── changes_requested ◀──owner──┬─────────────────┘
                                                               └──owner──▶ done ──owner commits
```

## Owner status commands
Type these in Claude Code; a hook makes the change and logs it, and the command never reaches Claude:
```
/ticket core approved             approve every core ticket still in draft
/ticket T-010 approved            approve one (or several: /ticket T-010 T-007 approved)
/ticket T-001 done                only if the latest review says VERDICT: PASS
/ticket T-001 changes_requested   send it back after a FAIL review
/ticket T-001 draft               reopen an approved ticket to change its scope
```
Editing the `status:` line by hand also works; the next prompt logs it as "(detected)".

## Log
Every ticket ends with an append-only `## Log` section: the full history from draft to commit.
| Who | What they log |
|---|---|
| hook | status changes made by Claude, blocked attempts, end-of-turn build/test results, activity summary at in_review |
| hook (owner, detected) | your status changes (approved, changes_requested, done) and your commits that mention the ticket ID |
| reviewer agents (via hook) | each review's verdict and report file |
| claude | the approved plan, decisions, deviations, AC → evidence summary (lines start `- claude · `; hooks add the time) |
| owner | anything you want on record (write `- owner · …`) |

## Backlog
**Core** — everything the brief requires. Build these first; tag `core-complete` when T-014 passes.
If you reach the 1-hour mark first, tag `timebox-1h` there (the brief's hard cap) and say so in the README.

| ID | Title | Depends on | Est. |
|---|---|---|---|
| T-001 | Scaffold the solution | — | 5m |
| T-002 | Domain model, seed data and tenant-scoped stores | T-001 | 10m |
| T-003 | Evidence search with injection flags | T-002 | 5m |
| T-004 | Risk evaluation and the trust boundary | T-003 | 15m |
| T-005 | Action registry, approval gate, RBAC and mock execution | T-002 | 10m |
| T-006 | Append-only audit log | T-002 | 5m |
| T-008 | Orchestrator, response contract and safe logging | T-004, T-005, T-006 | 15m |
| T-009 | Minimal API adapter and requests.http | T-008 | 10m |
| T-011 | Security review and gap tests | T-009 | 10m |
| T-012 | README, production notes, threat notes, AI usage | T-011 | 10m |
| T-014 | Submission readiness | T-012 | 5m |

Core estimate ≈ 100 minutes of AI-assisted build, plus reviews. Real times are in each ticket's log.

**Stretch** — only after core, in this order. Each one updates README "Scope and time"; re-run T-014 after.

| ID | Title | Depends on | Est. |
|---|---|---|---|
| T-010 | CLI adapter - demo and run | T-008 | 10m |
| T-007 | Idempotent execution | T-008 | 15m |
| T-015 | Audit hash chain and audit endpoint | T-006, T-009 | 10m |
| T-013 | CI workflow | T-001 | 5m |

IDs are stable identifiers, not build order. Live status: `/status`. Reviews: `docs/reviews/`.
