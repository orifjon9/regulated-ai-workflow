# T-017 review 2
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 no match for `interview\|take-home\|rubric\|the brief\|time box` in README.md, AI_USAGE.md, docs/ENGINEERING_GUIDE.md | PASS | Grep and shell search are unavailable to me, so I read all three files in full. No match for any alternative, nor for "brief's", "time-box" or "litera". Wording now reads "the requirements" (AI_USAGE.md:5, :10; ENGINEERING_GUIDE.md:82), "Time limit" (ENGINEERING_GUIDE.md:90) and "when presenting the project" (ENGINEERING_GUIDE.md:148). README.md:78 reads "Time spent: about 2 hours." `timebox-1h` (ENGINEERING_GUIDE.md:91) has no space, so it does not match `time box`. |
| AC2 plan lists every owner-only edit with file, line and replacement wording; owner confirms in the log when done | FAIL | Listing: PASS. Ticket log lines 50-53 now give file:line, old text and new text for CLAUDE.md, SPEC, DECISIONS and the three .claude files. This closes the review 1 SHOULD. I did not re-check those line numbers against the owner-only files, because my tools cannot search them. Confirmation: FAIL. The log has no `- owner · …` entry. Line 53 says the owner has not applied the edits, and line 54 says "AC2 open". The criterion requires the confirmation. |
| AC3 build and tests pass; no code changed | PASS | `dotnet build` gave 0 warnings and 0 errors. `dotnet test` gave 197 passed, 0 failed. `git status --porcelain` shows no change under src/ or tests/. |

## Scope
- Source edits are limited to README.md, AI_USAGE.md and docs/ENGINEERING_GUIDE.md, all in scope.
- `docs/tickets/T-014-submission.md` and `T-016-developer-guide-and-demo.md` show as modified. I did not diff them. Review 1 found only hook-added log lines.
- Nothing from "Out of scope" was built. CLAUDE.md, SPEC, DECISIONS and .claude/** are not in the modified list.

## Invariants
- None touched. Docs only; no code, test or config change.

## Findings
- [MUST] docs/tickets/T-017-neutral-wording.md (AC2) — no owner confirmation in the log. The owner has not applied the owner-only edits → the owner applies the edits and logs a `- owner · …` line, then Claude re-runs the grep. Or the owner amends AC2 via `/ticket T-017 draft`. Then re-review.
- [NIT] docs/ENGINEERING_GUIDE.md:91 — the `timebox-1h` tag name is still time-box wording. It does not match AC1, so it is acceptable.

VERDICT: FAIL
