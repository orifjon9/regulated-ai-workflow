# CLAUDE.md — Regulated AI Action Workflow Engine

## What this is
A take-home exercise for a Senior Software Engineer role. A tiny but serious workflow slice:
retrieve tenant-scoped fake evidence → evaluate risk (mocked AI) → return a cited recommendation →
block risky actions until a verified human approval exists → audit everything.

Read before changing code:
- `docs/SPEC.md` — requirements, fake data, contracts, scenarios, required tests
- `docs/ARCHITECTURE.md` — components, flow, trust boundary
- `docs/DECISIONS.md` — why things are the way they are
- `docs/tickets/` — the approved work. Nothing is built without an approved ticket.
- `.claude/rules/workflow.md` — how we work (always loaded)
- `docs/ENGINEERING_GUIDE.md` — the owner's guide to the workflow (for humans; you follow this file and the rules)

## Time box
The exercise targets 30–60 minutes of build. Small and sharp beats big.
Do not add features, packages, projects, layers or abstractions that `docs/SPEC.md` does not ask for.
If something seems missing from the spec, ask me instead of inventing it.

## Stack
- .NET 10 (`net10.0`), C# latest, `<Nullable>enable</Nullable>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- ASP.NET Core **minimal API**. Request validation: `builder.Services.AddValidation()` + DataAnnotations.
- `System.Text.Json` only.
- Tests: xUnit with plain `Assert`. Do NOT add FluentAssertions (v8+ is commercially licensed).
  Allowed test packages: `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`.
- No other NuGet packages without asking. No argument-parsing library for the CLI.

## Layout
```
RegulatedWorkflow.slnx          (.NET 10 default solution format; .sln is fine too)
src/RegulatedWorkflow.Core/    all domain logic + EVERY security check. No ASP.NET references.
src/RegulatedWorkflow.Api/     thin minimal API adapter (identity from headers)
src/RegulatedWorkflow.Cli/     (stretch, T-010) thin console adapter (identity from flags), calls Core in-process
tests/RegulatedWorkflow.Tests/ xUnit: unit tests on Core + a few API tests (WebApplicationFactory)
requests.http                  API scenarios for VS / Rider / VS Code REST Client
docs/tickets/                  T-0NN tickets: the plan, approved by the owner before implementation
docs/reviews/                  independent review reports (written only by reviewer agents)
```

## Commands
```
dotnet build
dotnet test
dotnet run --project src/RegulatedWorkflow.Api
# stretch (T-010):
dotnet run --project src/RegulatedWorkflow.Cli -- demo
```

## Security invariants (non-negotiable)
1. **Model output is advisory.** Only deterministic code in Core authorizes. Nothing from the model or
   from evidence can set `actionStatus`, `requiresApproval`, approval, or trigger execution.
2. **Evidence text is untrusted data.** Never branch on free text. Rules read structured metadata only
   (document `Kind`, `Tags`, vendor `DataCategories`). `InjectionDetector` may only add flags and escalate.
3. **Risk only escalates.** `finalRisk = max(modelRisk, ruleRisk)`. Nothing lowers risk.
4. **Fail closed.** Invalid/malformed/unknown-field model output → `high`. Unknown action → denied.
   Audit write failure → action not executed. Any exception before execution → not executed.
5. **Tenant isolation at the data layer.** Every store method takes `tenantId` as a required parameter and
   filters by it. Tenant comes only from `WorkflowRequest.TenantId` (caller identity), never from the
   body or question text. No "get by id" without tenant.
6. **Citations** must reference documents retrieved for this tenant in this run. Snippet text in responses
   comes from our store, never from the model.
7. **`approvedBy` is an untrusted claim.** Verify: approver exists in the SAME tenant, has role `Approver`,
   and is not the requester. Unknown and other-tenant approvers get the same reason code.
8. **Audit every run and every action attempt** (denied, blocked, invalid, executed, failed, replayed).
   The `action.attempted` event is written BEFORE execution. Audit and logs contain IDs, codes and hashes
   only — never raw question text, evidence snippets or document content.
9. **Idempotency keys** are scoped by tenant `(tenantId, key)` and bound to a request fingerprint.
   Only authorized executions reserve a key. Blocked/denied results are never cached.
10. **Stores are thread-safe singletons** (`ConcurrentDictionary`, `lock`). Register them with
    `AddSingleton`. Scoped/Transient would silently wipe audit and idempotency state per request.
11. **No existence oracle.** A vendor that exists only in another tenant returns the same 404 as a vendor
    that does not exist.

## Code style
- Records for data, enums for closed sets. Enums serialize as snake_case strings
  (`JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)`).
- One small class per responsibility; constructor injection; interfaces only at swap points
  (stores, `IRiskModel`, `IActionHandler`). Inject `TimeProvider`; never call `DateTime.UtcNow`.
- `async` + `CancellationToken` through the orchestrator.
- Return results, don't throw, for expected business outcomes (blocked, denied, invalid).
- No real LLM, no network calls, no secrets, no files written at runtime.
- Comments explain WHY (security reasoning), not what.

## Working agreement
The owner drives; Claude plans, builds and reports. Full rules: `.claude/rules/workflow.md`.
- **Tickets first.** Work only on the one ticket that is `in_progress`. Plan, wait for OK, build, test,
  set `in_review`. Only the owner approves tickets, marks them done, and commits.
- **Core before stretch.** The brief's time box is 30 minutes, hard cap 1 hour. `tier: core` tickets cover the
  brief; `tier: stretch` tickets start only when every core ticket is done (hook-enforced). See D17.
- **Every ticket keeps a `## Log`** (append-only): you log the approved plan, decisions, deviations and the
  AC → evidence summary; hooks log status changes, blocks, build/test results, review verdicts and commits.
- **Git is read-only for Claude.** The owner runs every git write. `/handoff` prepares the commands.
- **Independent review.** `/review T-0NN` runs the ticket-reviewer in a fresh context; it verifies each
  acceptance criterion with its own evidence and writes `docs/reviews/`.
- Never weaken, skip or delete a test to make it pass. If a test exposes a design problem, stop and tell me.
- When a security trade-off is unclear, ask rather than guess.
- If a hook blocks you, stop and explain; don't route around it.

## Commands (skills)
| Command | Who runs it | What it does |
|---|---|---|
| `/status` | owner | Board, latest verdicts, git state, AI activity stats (read-only) |
| `/plan-tickets [focus]` | owner | ticket-planner drafts tickets from SPEC (drafts only) |
| `/review-plan` | owner | plan-reviewer checks the backlog against SPEC |
| `/ticket T-0NN` | owner | plan → OK → implement → tests → in_review |
| `/ticket T-0NN… approved\|done\|changes_requested\|draft`, `/ticket core approved` | owner | status change by a hook; never reaches Claude (`done` needs a PASS review) |
| `/review T-0NN` | owner | independent ticket-reviewer verdict, report in docs/reviews |
| `/check` | owner | security-reviewer over all uncommitted changes |
| `/handoff T-0NN` | owner | summary + commit commands for the owner + draft AI log line |
| `/spec-change …` | owner | change docs and decisions before code |
| `add-workflow-action` | Claude (auto) | how to add an action like `exportPrivilegedSummary` |

## Controls (enforced, not just instructions)
- `.claude/settings.json`: starts in plan mode; bypass mode disabled; git writes, push, curl, `.env` denied;
  `dotnet new/add`, `.csproj` and spec/doc edits ask first; `.claude/` cannot be edited by Claude.
- Hooks in `.claude/hooks/`: git read-only allow-list; no shell file writes; ticket status transitions;
  no code without an `in_progress` ticket; agent write scopes; Core purity; safe logging; no skipped tests;
  package allow-list; core before stretch; append-only ticket logs; build + tests before finishing; reviewers
  must end with a VERDICT; ticket logs kept current automatically (`ticket-sync.mjs`); every tool call logged
  to `.claude/logs/tool-log.jsonl` (no contents).
