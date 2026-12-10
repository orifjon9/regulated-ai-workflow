# Developer guide

Where to start, how to run and test, and where each rule is proved. For how the work is organised
(tickets, reviews, hooks) see [ENGINEERING_GUIDE.md](ENGINEERING_GUIDE.md). For scenario output see
[DEMO.md](DEMO.md).

## 1. Run it in three commands
Prerequisite: the .NET 10 SDK. No database, network, model or secrets; all data is fake and in memory.

```bash
dotnet build
dotnet test                                        # 246 tests, no warnings
dotnet run --project src/RegulatedWorkflow.Api     # prints the address it listens on
```
- Send requests with the REST Client (VS Code), Visual Studio or Rider from [requests.http](../requests.http).
  Set `@baseUrl` at the top to the address the API printed.
- State lives in memory. Restart the API to reset vendor status and the audit log.
- CLI (T-010, stretch, built): `dotnet run --project src/RegulatedWorkflow.Cli -- demo` runs scenarios 1–12 in one process.
- Audit hash chain and auditor-only `GET /api/audit` (T-015, stretch, built): scenarios 16–17 in `requests.http`.
- CI (T-013, stretch): `.github/workflows/ci.yml` runs restore, build and test on push and pull request.
- Not built (stretch): idempotency (T-007).

## 2. Where to start reading
Follow one request from the outside in:
1. `src/RegulatedWorkflow.Api/Program.cs`: registers Core, JSON rules, the identity middleware.
2. `src/RegulatedWorkflow.Api/WorkflowEndpoints.cs`: reads identity from headers, builds a `WorkflowRequest`, maps the result to a status code.
3. `src/RegulatedWorkflow.Core/Workflow/WorkflowOrchestrator.cs` (`RunWorkflowAsync`): the fixed pipeline. Read this one twice.
4. `Evidence/EvidenceService.cs`: tenant-scoped documents plus injection flags.
5. `Risk/RiskEvaluator.cs`: prompt, mock model, strict parser, deterministic rules, `max(model, rules)`.
6. `Actions/ApprovalGate.cs`: role, threshold, approver checks. Then `ActionExecutor.cs` and `ActionRegistry.cs`.
7. `Audit/InMemoryAuditLog.cs`: append-only, per-tenant sequence, ids and hashes only.
8. `Workflow/WorkflowResponseValidator.cs`: the last check before a response leaves Core.

## 3. Repository map
| Path | What lives there |
|---|---|
| `src/RegulatedWorkflow.Core` | All domain logic and every security check. No ASP.NET references. |
| `src/RegulatedWorkflow.Api` | Thin adapter: headers in, `WorkflowRequest` to Core, result out. No business rules. |
| `tests/RegulatedWorkflow.Tests` | xUnit, plain `Assert`, hand-written fakes. Unit tests on Core plus API tests. |
| `docs/` | `SPEC.md`, `ARCHITECTURE.md`, `DECISIONS.md`, tickets (the plan and its log), reviews. |
| `requests.http` | The 15 API scenarios. |

## 4. Rules to keep when you change code
- Core has no ASP.NET, no `DateTime.UtcNow` (inject `TimeProvider`) and no `Random`.
- Every store method takes `tenantId`. Never add a "get by id" without it.
- Return results for expected outcomes (blocked, denied, invalid). Do not throw for them.
- Audit and logs hold ids, codes and hashes. Never question text, snippets or document content.
- Stores are singletons. Scoped or transient would silently wipe audit state per request.
- No new NuGet packages without asking.

## 5. How to add an action
Use the `add-workflow-action` skill in Claude Code, or by hand:
1. Add an `ActionDefinition` (name, approval threshold, allowed roles) and an `IActionHandler`.
2. Add it to the `ActionRegistry` built in `src/RegulatedWorkflow.Core/ServiceCollectionExtensions.cs`.
3. Add tests for role, threshold, a throwing handler and the audit events.
The only registered action today is `markVendorApproved`. An unknown action is denied and audited.

## 6. Troubleshooting
| Symptom | Cause |
|---|---|
| 401 on every request | Missing `X-Tenant-Id`, `X-User-Id` or `X-User-Role`. Roles are `viewer`, `analyst`, `approver`, `auditor`. Ids use `A-Z a-z 0-9 . _ -`, 1-64 characters. |
| 400 on a body that looks right | The body has an unexpected member (for example `tenantId`), a blank `question`, or a `vendorId` that is not lowercase letters, digits and `-`. |
| 404 for a vendor you can see elsewhere | The vendor belongs to another tenant. That looks the same as an unknown vendor on purpose. |
| Scenario results differ on a second run | Scenario 3 approves `vendor-x`. Restart the API. |
| `runId` and audit ids change | They are generated per run. |

## 7. Invariant to test
The rules in `CLAUDE.md` and the tests that prove them. Run one with `dotnet test --filter "FullyQualifiedName~<TestName>"`.
| # | Invariant | Tests |
|---|---|---|
| 1 | Model output is advisory | `ModelOutputWithActionStatus_RejectedEvenWhenOtherwiseLow`, `ManipulatedModelSaysLow_StillBlocked`, `Executor_CallsHandlerOnceWithVerifiedApproverNotTheClaim` |
| 2 | Evidence text is untrusted data | `RulesIgnoreDocumentText`, `Documents_AreUntrustedAndUnchanged`, `MaliciousSnippet_IsFlagged`, `PromptBuilder_DocumentCannotCloseOrForgeEvidenceElements` |
| 3 | Risk only escalates | `ManipulatedModelSaysLow_FinalStillHigh`, `InjectionFlag_EscalatesToMedium` |
| 4 | Fail closed | `MalformedJson_FailsClosed`, `ModelThrows_FailsClosedToHigh`, `AuditFailure_PreventsExecution`, `HandlerThrows_FailedAndAudited`, `UnknownAction_RejectedAndAudited` |
| 5 | Tenant isolation in the data layer | `TenantA_NeverReturnsTenantBDocuments`, `Query_IsTenantScoped`, `UpdateStatus_AffectsOnlyThatTenantsVendor` |
| 6 | Citations come from this run's store | `CrossTenantCitation_Rejected`, `ForeignCitation_Rejected`, `SnippetNotFromStore_Rejected` |
| 7 | `approvedBy` is an untrusted claim | `SelfApproval_Invalid`, `OtherTenantOrUnknownApprover_SameReason`, `ViewerAsApprover_LacksRole` |
| 8 | Audit every run and attempt, no raw text | `EveryAttempt_WritesActionAttempted`, `AttemptIsWrittenBeforeTheHandlerRuns`, `AuditHasNoRawText`, `Logs_HaveIdsButNoContent` |
| 9 | Idempotency keys scoped by tenant | No test: idempotency is not built (T-007). |
| 10 | Stores are singletons | `Stores_AreSingletons`, `Registration_IsSingleton` |
| 11 | No existence oracle | `CrossTenantVendor_SameAsUnknown404`, `CrossTenantVendor_IsIndistinguishableFromUnknown` |

## 8. Working with Claude Code in this repo
Work is ticket-first: `/ticket T-0NN` plans, you approve, Claude builds one ticket, `/review T-0NN` verifies it in a
fresh context, and you commit. Hooks enforce this. Details and commands: [ENGINEERING_GUIDE.md](ENGINEERING_GUIDE.md).
