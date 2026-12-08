# T-001 review 1
Build: succeeded, 0 warnings, 0 errors (`--no-incremental`) | Tests: 1 passed, 0 failed (0 skipped)

## Acceptance criteria
| AC | Result | Evidence |
|----|--------|----------|
| AC1 | PASS | Ran `dotnet build RegulatedWorkflow.slnx --no-incremental`: all 3 projects built, `0 Warning(s)`, `0 Error(s)`. |
| AC2 | PASS | Ran `dotnet test`: Passed 1, Failed 0. `tests/RegulatedWorkflow.Tests/SmokeTests.cs:10-13` boots the API through `WebApplicationFactory<Program>`, so a host startup failure would fail the test. |
| AC3 | PASS | `Directory.Build.props:3,5,7` sets `net10.0`, `Nullable` enable and `TreatWarningsAsErrors` true. None of the 3 `.csproj` files overrides them. All build outputs are under `net10.0`. |
| AC4 | PASS | The only `PackageReference`s are in `RegulatedWorkflow.Tests.csproj:8-12`: Mvc.Testing, TimeProvider.Testing, Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio. The Api and Core projects have none. |
| AC5 | PASS | `RegulatedWorkflow.Core.csproj:1-2` uses `Microsoft.NET.Sdk` with no references. `obj/project.assets.json` shows empty `libraries` and `projectReferences`, and only the `Microsoft.NETCore.App` framework reference. |

## Scope
- All in-scope items are present: the `.slnx` with 3 projects, the five build properties, the Api to Core and Tests to Core and Api references, both test packages and one smoke test.
- `public partial class Program` was not added. The ticket says "if needed", and the test compiles and passes without it.
- Outside the ticket's scope: `.gitignore`. The ticket log records it as a deviation the owner OK'd; I cannot verify that approval.
- Nothing from "Out of scope" was built: no CLI project, domain code, endpoints or extra packages.
- The staged `.docx`, `docs/reviews/plan-review-1.md` and `.claude/logs/*` changes are not T-001 deliverables.

## Invariants
- No security invariant is exercised yet. `Program.cs` only builds and runs an empty host, and Core has no code.
- The stack rules the diff touches hold: minimal hosting, no FluentAssertions or mocking packages, Core free of ASP.NET.

## Findings
- [SHOULD] `.gitignore:3`: `.claude/logs/` has no effect on `ticket-state.json` and `tool-log.jsonl`, which are already in the index (`git status` shows `AM`). The next commit will include them. Fix: the owner decides whether they should be committed. If not, run `git rm --cached .claude/logs/ticket-state.json .claude/logs/tool-log.jsonl` before committing.
- [NIT] `Directory.Build.props:4`: the build uses SDK 11.0.100 (`project.assets.json`, `SdkAnalysisLevel`) and there is no `global.json`, so `LangVersion latest` follows whichever SDK the machine has. Code could compile here and fail on a .NET 10 SDK. Fix: if the submission must build on SDK 10, ask for a `global.json` pin. The ticket does not require one.
- [NIT] `tests/RegulatedWorkflow.Tests/SmokeTests.cs:13`: `Assert.NotNull(client)` cannot fail; the real check is that `CreateClient()` does not throw. This is acceptable for a smoke test.

## Review notes
- My first shell call (`git status` chained with `cd` and `ls`) was blocked by `guard-bash`. I then used only plain read-only git, `dotnet build`/`test` and the Read tool.

VERDICT: PASS
