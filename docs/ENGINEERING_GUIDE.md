# Engineering guide

How to work on this project. `CLAUDE.md` tells Claude Code how to behave; this guide tells the engineer
(the owner) how to drive the work.

**The model in one line:** the owner decides, Claude Code builds one approved ticket at a time, an independent
reviewer verifies it, and the owner commits.

---

## 1. Roles

| Role | Does | Never does |
|---|---|---|
| **Owner** (you) | Approves tickets and plans, reads reviews, marks tickets done, commits, pushes, tags | Lets work start without an approved ticket |
| **Claude Code** | Plans and builds the ticket in progress, writes tests, keeps the ticket log | Approves or closes tickets, runs git writes, edits `.claude/`, starts the next ticket |
| **ticket-reviewer** | Verifies one ticket against its acceptance criteria, in a fresh context | Edits code or tickets |
| **plan-reviewer** | Checks the backlog against the spec before coding | Rewrites tickets |
| **security-reviewer** | Reviews uncommitted changes against the security invariants | Fixes anything |
| **ticket-planner** | Drafts new tickets from the spec | Approves them |
| **test-writer** | Adds tests under `tests/` for the ticket in progress | Changes `src/` |

These limits are enforced by hooks and permissions, not just written down.

---

## 2. Starting a session

```bash
cd regulated-ai-workflow
claude
```
- The session starts in **plan mode** (read-only) and shows the ticket board.
- The status line under the prompt shows the active ticket and counts.
- Run `/status` for the full board, latest review verdicts, git state and the next action.

---

## 3. Ticket lifecycle

```
draft ──owner──▶ approved ──/ticket──▶ in_progress ──Claude──▶ in_review ──/review──▶ verdict
                                                                                     │
          owner: /ticket T-0NN done (PASS) ◀────────────────────────────────────────┤
          owner: /ticket T-0NN changes_requested (FAIL) ──▶ /ticket T-0NN again ◀────┘
```

| Status | Meaning | Set by |
|---|---|---|
| `draft` | Planned, editable, not yet agreed | Claude (planner) or owner |
| `approved` | Agreed scope; frozen | **Owner** |
| `in_progress` | Being built (only one at a time) | Claude, after the owner OKs the plan |
| `in_review` | Built, tests green, waiting for review | Claude |
| `changes_requested` | Review failed; fix only the findings | **Owner** |
| `done` | Reviewed (PASS) and accepted | **Owner** |

Once a ticket leaves `draft`, its scope and acceptance criteria can't be changed by Claude. To change them,
reopen it: `/ticket T-0NN draft`.

---

## 4. Working one ticket

| Step | You type / do | What happens |
|---|---|---|
| 1 | `/ticket T-0NN` | Claude reads the ticket, spec and rules, and replies with a plan: files, the test for each acceptance criterion, risks. |
| 2 | Read the plan. Correct it in one reply if needed. | — |
| 3 | **Shift+Tab** out of plan mode | This is your approval. Claude sets `in_progress` and logs the plan. |
| 4 | Watch, or step away | Claude builds and tests. It can't finish a turn with a failing build or test. |
| 5 | — | Claude logs the evidence per criterion and sets `in_review`. |
| 6 | `/review T-0NN` | An independent reviewer checks every criterion and writes `docs/reviews/T-0NN-review-N.md`. |
| 7 | Read the review | PASS → step 8. FAIL → `/ticket T-0NN changes_requested`, then `/ticket T-0NN` again. |
| 8 | `/ticket T-0NN done` | Allowed only if the latest review is PASS. |
| 9 | `/handoff T-0NN` | Prints a summary, the commit commands and a draft line for your AI log. |
| 10 | Run the commit commands | The message contains `Ticket: T-0NN`, so the commit is recorded in the ticket log. |
| 11 | **Shift+Tab** back to plan mode | Ready for the next ticket. |

---

## 5. Order of work

**Core** (everything the brief requires), in this order:

T-001 → T-002 → T-003 → T-004 → `/check` → T-005 → T-006 → T-008 → T-009 → T-011 → T-012 → T-014

**Stretch** (only after every core ticket is `done`; a hook enforces this):

T-010 CLI → T-007 idempotency → T-015 audit chain + endpoint → T-013 CI

**Time box:** the brief allows 30 minutes, hard cap 1 hour.
- At the 1-hour mark, wherever you are: `git tag timebox-1h`
- When T-014 passes: `git tag core-complete`
- The README's "Scope and time" section states what was built within the cap and what came after.

---

## 6. Command reference

**Your status commands** (handled by a hook; Claude never sees them):
```
/ticket core approved             approve every core ticket still in draft
/ticket T-010 approved            approve one or more (T-010 T-007 approved)
/ticket T-0NN done                accept a ticket (latest review must be PASS)
/ticket T-0NN changes_requested   send it back after a FAIL review
/ticket T-0NN draft               reopen an approved ticket to change its scope
```
Editing the `status:` line by hand also works; the next prompt records it in the log as "(detected)".

**Work commands:**
| Command | Use it to |
|---|---|
| `/status` | See the board, next action, time box and AI activity numbers |
| `/ticket T-0NN` | Plan and build an approved ticket |
| `/review T-0NN` | Get an independent verdict on a ticket in review |
| `/check` | Security review of all uncommitted changes |
| `/handoff T-0NN` | Prepare the commit for a done ticket |
| `/review-plan` | Review the whole backlog against the spec |
| `/plan-tickets [focus]` | Draft new tickets (e.g. `/plan-tickets exportPrivilegedSummary`) |
| `/spec-change <what>` | Change the spec and decisions before changing code |

**Run `/review-plan` and `/check` outside plan mode** (Shift+Tab first), so the reviewer can save its report.

---

## 7. Permission modes

| Mode | When to use |
|---|---|
| **Plan** (default at start) | Reading, planning, `/status`, `/ticket` planning step |
| **Default** (asks before each edit) | First tickets, the trust-boundary work (T-004, T-008), anything you want to watch closely |
| **Accept edits** | A clear, approved plan on a small ticket |

Bypass mode is disabled for this project.

---

## 8. Ticket logs

Every ticket ends with `## Log`, its full history from draft to commit. It is append-only: no one can edit or
delete an entry.

| Who | What gets logged |
|---|---|
| Hooks | Status changes, your approvals and "done", blocked attempts, build/test results, activity summary at review, review verdicts, commits mentioning the ticket |
| Claude | The approved plan, decisions, deviations, the evidence per criterion, open questions |
| You | Anything you want on record: add a last line `- owner · your note` (the time is added for you) |

Use the logs for `AI_USAGE.md` and in the interview: each one shows what was planned, what was blocked and what the
review caught.

---

## 9. Reviews

| Report | Written by | Triggered by |
|---|---|---|
| `docs/reviews/plan-review-N.md` | plan-reviewer | `/review-plan` |
| `docs/reviews/T-0NN-review-N.md` | ticket-reviewer | `/review T-0NN` |
| `docs/reviews/security-review-N.md` | security-reviewer | `/check` |

How to read a ticket review:
1. Check the acceptance-criteria table: every row needs evidence the reviewer checked itself.
2. Read every **MUST** finding. Any MUST, or any failed criterion, means FAIL.
3. SHOULD and NIT findings are your call: fix now (send it back) or note them in the log.
4. Reports are never overwritten. Review 2 means a second round.

---

## 10. When a hook blocks Claude

A block means the action broke a project rule. Claude is told to stop and explain, not to find a way around it.
The block is also recorded in the ticket log.

| Block message mentions | Meaning | What you do |
|---|---|---|
| git write (`commit`, `add`, `switch`…) | Git is read-only for Claude | Run git yourself; use `/handoff` for the commands |
| "No ticket is in progress" | Code change without an active ticket | Approve a ticket, then `/ticket T-0NN` |
| "status … is not yours to make" | Claude tried to approve or close a ticket | Use your status commands |
| "frozen" | Claude tried to change an approved ticket's scope | Decide: reopen with `/ticket T-0NN draft`, or keep the scope |
| "append-only" | A log entry was edited or removed | Nothing; Claude should append instead |
| "Core must stay pure" | Clock, network, file or ASP.NET use in Core | Expect Claude to inject `TimeProvider` or move the code to an adapter |
| "Safe logging" | Question or document text in a log call | Expect Claude to log IDs only |
| "Package … not on the allow-list" | A new NuGet package | Decide; if yes, record a decision in `docs/DECISIONS.md` and add it yourself |
| "Core before stretch" | Stretch ticket started too early | Finish core first, or re-tier the ticket |
| "Never skip a test" | `Skip =` in a test | Expect a real fix, or an explanation of why the test is wrong |

---

## 11. Changing the plan

| Situation | Do this |
|---|---|
| A spec detail is wrong or missing | `/spec-change <what>` — docs and decisions first, code after |
| An approved ticket's scope must change | `/ticket T-0NN draft`, edit it (or ask Claude to), re-approve |
| New work is needed | `/plan-tickets <focus>` → review the draft → `/ticket T-0NN approved` |
| A review finding is out of scope | Leave a `- owner · …` log line and create a new ticket for it |

---

## 12. Rules of the code (summary)

The full list is in `CLAUDE.md` ("Security invariants") and `.claude/rules/`.
- The model recommends; code authorizes. Risk can only go up.
- Tenant comes from identity, never from input; every store filters by tenant.
- Evidence text and model output are untrusted; fail closed on anything invalid.
- Audit every run and every action attempt, before execution; IDs and hashes only.
- Core is pure (no clock, network, file system or ASP.NET); adapters stay thin.
- Tests are deterministic, never skipped, and assert what must *not* happen.

---

## 13. Troubleshooting

| Problem | Fix |
|---|---|
| No review file in `docs/reviews/` | You were in plan mode. Shift+Tab, run the review again, approve the write. |
| `.claude/` folder not visible | Hidden folder: `ls -la`, or Cmd+Shift+. in Finder, or open in VS Code. |
| `/hooks` doesn't list UserPromptExpansion | Update Claude Code. Meanwhile, change statuses by editing the `status:` line. |
| Claude keeps rerunning build/test at the end of each turn | A code file changed; that's expected. It skips when nothing changed since the last green run. |
| Two tickets show `in_progress` | Set one back by hand (e.g. to `approved`); code edits stay blocked until exactly one is in progress. |
| The status line is blank | Run Claude Code from the repo root; check `node --version` is 18+. |
| A hook error mentions `node` | Node 18+ must be on PATH for the hooks. |

---

## 14. Before you submit

Ticket T-014 covers it. In short: fresh clone → `dotnet test` → run the API; no `prep/`, `.claude/logs/`, `bin/` or
`obj/` in git; time spent in the README; tags in place; make the repo public on interview day and open it logged
out to check.
