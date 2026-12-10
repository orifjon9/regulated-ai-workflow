# T-016 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 197 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 build/test/run/request from the guide alone | OPEN (owner) | Ticket says the owner checks on a fresh clone; no evidence of that run in the log. Guide section 1 lists build, test, run and `requests.http` with `@baseUrl`; commands match README and `dotnet build`/`dotnet test` pass here. |
| AC2 every scenario has an owner-captured response, labelled | PASS, with caveat | `docs/DEMO.md:3-4` and `:13-15` label them captured by the owner. All 15 scenarios have a response (1, 2-8 table, 9, 10, 11a/b, 12-15). I cannot verify who produced them; the ticket log says the owner pasted them. Scenarios 2-8 are abridged and labelled. |
| AC3 scenario numbers and requests match `requests.http` | PASS | Read both files. Callers, vendors, `approvedBy` and actions match for 1-10, 11a (vendor-q), 11b (vendor-zz), 12 (exportPrivilegedSummary), 13 (no headers), 14 (no question), 15 (body tenantId). Expected outcomes match the comments (e.g. 4 self_approval, 5/6 approver_not_found, 7 approver_lacks_role, 8 role_not_permitted). |
| AC4 every cited test name exists in `tests/` | PASS | Compared all 30 distinct names in guide section 7 against `dotnet test --list-tests` output. All exist (for example `TrustBoundaryTests.CrossTenantCitation_Rejected`, `AuditFlowTests.AttemptIsWrittenBeforeTheHandlerRuns`, `ServiceRegistrationTests.Stores_AreSingletons`). Invariant 9 is honestly marked "no test: not built". |
| AC5 README links both; no TODO; each under about 150 lines | PASS | `README.md:77-78` link both files. Read both new files in full: no TODO. DEVELOPER_GUIDE.md is 82 lines, DEMO.md is 111. |

## Scope
- Changed: `docs/DEVELOPER_GUIDE.md` (new), `docs/DEMO.md` (new), `README.md` (two link lines), the T-016 ticket file.
- `git status` also shows `docs/tickets/T-017-neutral-wording.md` modified. That is another ticket's file, outside T-016. The owner should confirm it belongs in this commit.
- No code, packages, OpenAPI or CLI added. Nothing from "Out of scope" was built.

## Invariants
- Docs only. No code touched. The captured responses show no raw question text in the audit fields (IDs only) and identical 404 bodies for 11a/11b (invariant 11). Scenarios 5 and 6 show the same `statusReason` (invariant 7).

## Findings
- [SHOULD] `docs/DEMO.md:4` — AC1 has no recorded owner fresh-clone run. The criterion stays open until the owner records it in the log.
- [SHOULD] `docs/DEMO.md:40-46` — the ids in the abridged table were typed by hand (the ticket log says so). I could not check them against the original pastes. The owner should spot-check a few.
- [NIT] `docs/DEMO.md:4` — capture date is 2026-12-10, but the ticket log shows the doc written on 2026-12-09 and today is 2026-12-09. Confirm the date, or drop it.
- [NIT] `docs/DEVELOPER_GUIDE.md:12` — hardcodes "197 tests". It will go stale on the next test change.
- [NIT] Several guide source paths (`ActionExecutor.cs`, `ActionRegistry.cs`, `Program.cs`) were not individually opened. I confirmed only `WorkflowOrchestrator.cs`, `EvidenceService.cs`, `RiskEvaluator.cs`, `ApprovalGate.cs`, `InMemoryAuditLog.cs`, `WorkflowResponseValidator.cs`, `WorkflowEndpoints.cs` and `ServiceCollectionExtensions.cs`. All of those exist at the stated paths.
- Tooling note: Grep and Glob were unavailable and `git grep` was blocked by the Bash hook. I used `dotnet test --list-tests` and Read instead. I did not work around the block.

No MUST findings. AC1 (owner-run) is the only open item, and the ticket defines it as the owner's check, so it is not a defect in the deliverable.

VERDICT: PASS
