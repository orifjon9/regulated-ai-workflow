# T-010 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 212 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 demo exits 0, expected outcome per built scenario | PASS | `DemoRunner.cs:16-31` lists scenarios 1-12 (13 entries) with expected outcomes; `RunAsync` returns false on any mismatch and `Program.cs:36` maps that to exit 0/1. `CliTests.Demo_AllScenariosMatchExpected` (seen passing) asserts allMatch, `[ok]` count == Scenarios.Count and no "MISMATCH". I could not run `dotnet run` (reviewer shell limited); exit code 0 is by code reading. |
| AC2 `run` with scenario 1 flags prints API-shaped JSON | PASS | `CliTests.Run_Scenario1_HasApiShape` parses scenario 1 flags, runs the orchestrator, renders with `DemoRunner.Render` (`CoreJson.Options`, same as API) and asserts riskLevel high, blocked_pending_approval, requiresApproval, corr-a-vx-001 in securityFlags and NOT in citations. |
| AC3 unknown command / missing `--tenant` -> usage, exit 2 | PASS | `ParseArgs_BadInput_ReturnsError` covers `bogus`, missing `--tenant`, bad role, dangling/repeated/unknown flag, extra demo arg (Error set, Request null). `Program.cs:20-25` prints usage and returns 2 when Error is set. Exit code itself is not test-asserted (see SHOULD). |
| AC4 `--help` says `--role` is a demo convenience, not an auth model | PASS | `CliArguments.cs:19`; `Help_SaysRoleIsNotAuth` asserts the exact sentence; `ParseArgs_Help_HasNoError` plus `Program.cs:15-19` print usage, exit 0. |
| AC5 README lists CLI after the core with run command | PASS | `README.md:15,17-18` (run command, `run` flags, role note) and `README.md:79` ("Stretch (built after the core)"). |

## Scope
- In scope: new `src/RegulatedWorkflow.Cli` (Program, CliArguments, DemoRunner, csproj), slnx entry, test csproj reference, README, `CliTests.cs`.
- `docs/DEVELOPER_GUIDE.md` edit (CLI line, test count 212) is not in the ticket's scope list but was in the approved plan and is consistent. The T-016 ticket diff is only a hook-added commit log line.
- Out of scope respected: no HTTP calls, no argument-parsing package. The csproj uses `FrameworkReference Microsoft.AspNetCore.App`, not a NuGet package (allowed, explained in a csproj comment).
- Deviation, disclosed in the log: demo omits scenarios 13-15 (API-adapter checks) and the audit chain status, which `.claude/rules/cli.md` mentions but T-015 is not built. Documented in the README.

## Invariants
- No business logic in the CLI: all checks run via `WorkflowOrchestrator` in Core; tenant comes from `--tenant` and goes only into `WorkflowRequest.TenantId` (inv. 5).
- Audit read in demo is tenant-scoped (`Query("tenant-a")`) and prints sequence, type, run id and outcome only. `Demo_OutputHasNoQuestionText` checks the question text is absent from the audit section (inv. 8).
- `--role` parses names only; numeric values are rejected (tested). `--role` is documented as a demo convenience.
- Stores are singletons via the shared `AddRegulatedWorkflowCore()`, so state persists across scenarios (inv. 10). Scenario 3 relies on this and is expected to pass.
- Core is untouched (no Core diff), so the purity rule holds.

## Findings
- SHOULD src/RegulatedWorkflow.Cli/Program.cs:20-25 — exit code 2 (AC3) and exit 0 (AC1/AC4) are not asserted by any test, only the parser result. The ticket accepts pasted command output as the test, but I could not reproduce it. Optional: move the dispatch into a testable method that returns the exit code.
- NIT tests/CliTests.cs:45 — `Split("tenant-a audit events")[1]` throws an unhelpful IndexOutOfRange if the header changes.

VERDICT: PASS
