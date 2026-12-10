# T-017 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 no match for `interview\|take-home\|rubric\|the brief\|time box` in README.md, AI_USAGE.md, docs/ENGINEERING_GUIDE.md | PASS | Grep and shell search were unavailable to me, so I read all three files in full. No match for the pattern or for "brief's", "time-box" or "litera". The `git diff HEAD` hunks match the claimed edits: README.md:78, AI_USAGE.md:5 and :10, ENGINEERING_GUIDE.md:82, 90, 112, 148, 229. The remaining "timebox-1h" tag at ENGINEERING_GUIDE.md:91 has no space, so it is not a match for `time box`. |
| AC2 plan lists every owner-only edit with file, line and replacement wording; owner confirms in the log when done | FAIL | The list is in the ticket log (CLAUDE.md:4 and :89, SPEC, DECISIONS, three .claude files). Several entries give lines and some wording, but only for CLAUDE.md. The SPEC and DECISIONS entries give lines with "the brief" -> "the requirements" and no per-line text. There is no owner confirmation in the log, and the log itself says "AC2 open". I did not re-verify the listed line numbers, because those files are out of my read tooling here. |
| AC3 build and tests pass; no code changed | PASS | I ran `dotnet build` (0 warnings, 0 errors) and `dotnet test` (197 passed). `git diff HEAD` shows no change under src/ or tests/. |

## Scope
- Edits are limited to README.md, AI_USAGE.md and docs/ENGINEERING_GUIDE.md, all in scope.
- The T-014 and T-016 ticket diffs are only hook-added "owner committed 356d285" log lines. They are not implementer edits.
- Nothing from "Out of scope" was built. CLAUDE.md, SPEC, DECISIONS and .claude/** are untouched.
- Deviation: the ENGINEERING_GUIDE.md:90 heading became "Time limit". This is logged and is needed to satisfy AC1.

## Invariants
- None touched. Docs only; no code, test or config change.
- `.claude/rules/docs.md` says to leave "Time spent" for the owner. The edit to README.md:78 removes only the parenthetical and keeps the owner's "about 2 hours".

## Findings
- [MUST] docs/tickets/T-017-neutral-wording.md (AC2) — the owner has not confirmed in the log that the owner-only edits are applied. The criterion is not satisfied → the owner applies the edits and logs a `- owner · …` line, or amends AC2 via `/ticket T-017 draft`. Then re-review.
- [SHOULD] ticket log AC2 entry — the SPEC and DECISIONS items lack exact per-line replacement text, although the AC asks for "file, line and replacement wording" → add the wording, or state that the same substitution applies to every line.
- [NIT] docs/ENGINEERING_GUIDE.md:91 — the tag name `timebox-1h` is still time-box wording. It does not match AC1, so it is acceptable.

VERDICT: FAIL
