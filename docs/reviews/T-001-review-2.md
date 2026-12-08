# T-001 review 2
Build: succeeded, 0 warnings, 0 errors (`--no-incremental`) | Tests: 1 passed, 0 failed (0 skipped)

## Acceptance criteria
| AC | Result | Evidence |
|----|--------|----------|
| AC1 | PASS | Ran `dotnet build RegulatedWorkflow.slnx --no-incremental`: Core, Api and Tests built, `0 Warning(s)`, `0 Error(s)`. |
| AC2 | PASS | Ran `dotnet test RegulatedWorkflow.slnx`: Passed 1, Failed 0, Total 1, on `net10.0`. `tests/RegulatedWorkflow.Tests/SmokeTests.cs:10-11` boots the API through `WebApplicationFactory<Program>`, so a host startup failure fails the test. |
| AC3 | PASS | `Directory.Build.props:3,5,7` sets `net10.0`, `Nullable` enable and `TreatWarningsAsErrors` true. None of the 3 `.csproj` files overrides them, and no other props file is tracked. |
| AC4 | PASS | The only `PackageReference`s are in `tests/RegulatedWorkflow.Tests/RegulatedWorkflow.Tests.csproj:8-12`: Mvc.Testing, TimeProvider.Testing, Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio. Api and Core have none. |
| AC5 | PASS | `RegulatedWorkflow.Core.csproj` uses `Microsoft.NET.Sdk` with no references. Core's `obj/project.assets.json` has empty `libraries` and `projectReferences`, and only the `Microsoft.NETCore.App` framework reference. |

## Scope
- All in-scope items are present: `.slnx` with 3 projects, the five build properties, Api to Core and Tests to Core and Api references, both test packages, one smoke test.
- `public partial class Program` was not added. The ticket says "if needed", and the test compiles and passes without it.
- Outside the ticket's scope: `.gitignore`. The ticket log records it as a deviation the owner OK'd; I cannot verify that approval.
- Nothing from "Out of scope" was built: no CLI project, domain code, endpoints or extra packages.

## Invariants
- No security invariant is exercised yet: `Program.cs` builds and runs an empty host, and Core has no code.
- Stack rules the diff touches hold: minimal hosting, no FluentAssertions or mocking packages, Core free of ASP.NET.

## Findings
- [NIT] `docs/Regulated AI Workflow Engine — Architecture Guide.docx`: staged with the T-001 files but not part of the ticket. I did not inspect its contents. Fix: the owner decides whether it belongs in this commit or in the repository.
- [NIT] `Directory.Build.props:4`: the build uses SDK 11.0.100 (Core `project.assets.json`, `SdkAnalysisLevel`) and there is no `global.json`, so `LangVersion latest` follows the installed SDK. Code could compile here and fail on a .NET 10 SDK. Fix: if the submission must build on SDK 10, add a `global.json` pin. The ticket does not require one.
- [NIT] `tests/RegulatedWorkflow.Tests/SmokeTests.cs:13`: `Assert.NotNull(client)` cannot fail; the real check is that `CreateClient()` does not throw. Acceptable for a smoke test.

## Review notes
- Review 1's SHOULD (`.claude/logs/*` in the index) is resolved: `git ls-files` shows no log files, and they are listed as ignored.
- My first shell call (`cd`, `ls` and `git` chained) was blocked by `guard-bash`. I then used only plain read-only git, `dotnet build`/`test` and the Read tool.

VERDICT: PASS
