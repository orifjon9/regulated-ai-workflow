# T-001 review 3
Build: succeeded, 0 warnings, 0 errors | Tests: 1 passed, 0 failed

Note: the ticket is already `done` and committed (d53d43c). This is a re-verification of the committed scaffold. Working-tree changes are outside the code (docs and .claude only).

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 build 0 warn / 0 err | PASS | `dotnet build` ran by me: "0 Warning(s) 0 Error(s)". |
| AC2 test runs and passes (1 smoke test) | PASS | `dotnet test` ran by me: Passed 1, Failed 0. `SmokeTests.Solution_Builds` (SmokeTests.cs:8) boots `WebApplicationFactory<Program>`, creates a client and asserts it is not null. That is a weak assertion, but it is all the ticket asks for. |
| AC3 net10.0, nullable, warnings-as-errors from props | PASS | Directory.Build.props:3-7 sets net10.0, LangVersion latest, Nullable enable, ImplicitUsings enable, TreatWarningsAsErrors true. The three csproj files set no TargetFramework or Nullable overrides. |
| AC4 only allowed packages | PASS | Only the Tests csproj has PackageReferences: Mvc.Testing, TimeProvider.Testing, Test.Sdk, xunit, xunit.runner.visualstudio. The last three are template packages the ticket allows. Api and Core have none. |
| AC5 Core has no ASP.NET reference | PASS | Core.csproj uses `Microsoft.NET.Sdk` with no references or FrameworkReference. |

## Scope
- In scope items are present: slnx with 3 projects, Api to Core, Tests to Core and Api, and Program.cs.
- No CLI, domain code, endpoints or extra packages.
- The `.gitignore` was added with the owner's approval, logged in the ticket.
- Working-tree modifications to .claude, CLAUDE.md, docs/tickets/README.md and T-002 are not T-001 code. Only the T-001 ticket file differs, which is the log and status.

## Invariants
None of the security invariants apply to this empty scaffold. There are no stores, endpoints or logging. Core purity holds.

## Findings
- [NIT] src/RegulatedWorkflow.Api/Program.cs — the ticket suggests `public partial class Program { }` if needed. It is absent, and the test compiles and passes, so visibility is already handled. If the Mvc.Testing package is what grants it, that is implicit, so add the explicit partial class if a later ticket breaks.
- [NIT] SmokeTests.cs:13 — `Assert.NotNull(client)` can never fail once `CreateClient` returns. Consider asserting a real response once `/health` exists (T-0xx).
- The shell hook blocked `find` and `ls`, so I could not list `docs/reviews/` or confirm there are no stray source files. I relied on `git ls-files src tests`, which shows only the five expected files.

VERDICT: PASS
