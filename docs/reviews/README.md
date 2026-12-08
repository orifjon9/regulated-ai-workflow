# Reviews

Independent review reports, written only by reviewer agents (a hook enforces this):

| File | Written by | Command |
|---|---|---|
| `plan-review-N.md` | plan-reviewer | `/review-plan` |
| `T-0NN-review-N.md` | ticket-reviewer | `/review T-0NN` |
| `security-review-N.md` | security-reviewer | `/check` |

Each report ends with a `VERDICT:` line. The owner reads it and decides: `done` or `changes_requested`.
Reports are kept (not overwritten) as an audit trail of how the AI's work was checked.
