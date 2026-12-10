# T-013 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 246 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 valid YAML, uses only actions/checkout and actions/setup-dotnet | PASS | `.github/workflows/ci.yml` read in full. The only `uses:` lines are `actions/checkout@v4` (line 16) and `actions/setup-dotnet@v4` (line 17). setup-dotnet uses `10.0.x`. Steps are restore, build `--no-restore`, test `--no-build`, as in scope. The structure is well-formed. I did not run a YAML parser because the shell is restricted. |
| AC2 `permissions` is `contents: read` | PASS | ci.yml lines 8-9, top level, and it is the only permission. |
| AC3 run green after owner push | NOT YET MET | This needs the owner's push and a green run. It is correctly left unchecked in the ticket, and the README says the first green run is unconfirmed. This is outside what a reviewer can verify. |

## Scope
- Workflow file: in scope.
- README badge line: in scope. It still has an `OWNER/REPO` placeholder with an HTML comment telling the owner to replace it. The badge will not resolve until then.
- README and DEVELOPER_GUIDE wording edits: minor doc updates that report T-013 status. The README edit placed the T-013 bullet under the "Stretch (built after the core)" list, directly after the CLI bullet, so it reads as a sub-item of the CLI. This is cosmetic.
- T-015 ticket diff: only a hook-appended commit log line. Not an implementer change.
- Nothing from "Out of scope" was built (no deploy, secrets, release or coverage jobs).

## Invariants
No source code changed. No secrets are used and the token is read-only. The CI file does not touch tenant isolation, audit or any other runtime invariant.

## Findings
- [SHOULD] README.md:3 — the badge URL still has the `OWNER/REPO` placeholder. → The owner replaces it before pushing.
- [NIT] README.md "Scope and time" — the CI bullet is nested after the CLI bullet and reads as part of it. → Make it its own bullet line.
- [NIT] ci.yml:16-17 — actions are pinned by major tag, not SHA. This is documented in a comment and is acceptable here.
- [NIT] The local SDK is 11.0.100, while CI uses SDK 10. The `TreatWarningsAsErrors` result on SDK 10 is only confirmed by the first CI run (AC3).

AC1 and AC2 pass. AC3 is an owner-run check that is explicitly deferred in the ticket. There are no MUST findings. The ticket should not be marked done until the owner logs a green run.

VERDICT: PASS
