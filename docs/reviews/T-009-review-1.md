# T-009 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 183 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 missing identity header → 401 ProblemDetails | PASS | WorkflowEndpoints.cs:21-22, 48-57. Test `MissingIdentity_401` has 6 cases: missing tenant, user and role, empty tenant, unknown role, numeric role. It asserts `application/problem+json` with status 401, no audit events, and vendor status unchanged. |
| AC2 scenario 1 → 200, exact SPEC §4 shape, `blocked_pending_approval` | PASS | `Scenario1_ShapeMatchesSpec` asserts the exact 13 top-level keys, the nested citation and flag keys, and the status, risk, recommendation and missingEvidence values. It also asserts that corr-a-vx-001 is a flag and not a citation, and that vendor status is still PendingReview. |
| AC3 invalid body → 400; unknown action → 400 plus audited `action.attempted` | PASS | `InvalidInput_400` has 8 cases: missing question, missing vendorId, empty question, bad vendorId, extra tenantId, extra role, malformed JSON, empty body. Each asserts 400, no exception text, and vendor unchanged. `OverLongQuestion_400` covers the length limit. `UnknownAction_400AndAudited` asserts the events `[workflow.evaluated, action.attempted]` with outcome `unknown_action`, and that the action name is not echoed. |
| AC4 cross-tenant vendor 404 identical to unknown vendor | PASS | `CrossTenantVendor_SameAsUnknown404` asserts that both responses are 404 problem+json with byte-identical bodies, and that the body does not contain "vendor-q". Program.cs:15 removes traceId, and WorkflowEndpoints.cs:45-46 uses fixed titles. |
| AC5 no exception messages or stack traces in errors | PASS | Inspection: every non-200 body comes from the fixed-title `Problem()`, and Program.cs:33 `UseExceptionHandler` with `AddProblemDetails` handles the rest. `CoreFailure_500_HasNoInternals` uses a throwing audit log, asserts the message is absent, and asserts the vendor is unchanged. `UnhandledException_500_HasNoInternals` also checks headers. |

## Scope
- Files changed are the Api project (Program.cs, RunWorkflowBody.cs, WorkflowEndpoints.cs), `requests.http` and ApiTests.cs. These match the approved plan.
- `GET /api/audit` is not built, as required. `OtherRoutes_DoNotExist` asserts this.
- No packages were added, and the Core project is untouched.
- Extra tests beyond the ticket (health, question-only, role case, idempotency pass-through) are within the adapter's scope.
- `requests.http` covers scenarios 1, 2 and 4-10, plus the 404, 400 and 401 cases. It was not run against a live server.

## Invariants
- 5: Tenant, user and role come only from headers. `RunWorkflowBody` has no such fields, and `UnmappedMemberHandling.Disallow` is set. `InvalidInput_400` tests the body-tenantId case.
- 4: The role header is parsed by name only, so numbers cannot select a role. `CoreFailure_500_HasNoInternals` shows an audit failure leaves the vendor unchanged.
- 10: Stores are registered only through `AddRegulatedWorkflowCore()`. The adapter registers none.
- 11: The two 404 bodies are identical (AC4).
- 8: No question text is logged or echoed by the adapter.
- Enums use `JsonStringEnumConverter` with snake_case and `allowIntegerValues: false` (Program.cs:24-25).

## Findings
- [SHOULD] WorkflowEndpoints.cs:14-22 — The identity check runs inside the handler, after body binding and validation. A request with no identity headers and an invalid body returns 400 instead of 401, and tells an unauthenticated caller about validation. No test covers this combination. → Check identity first, for example with an endpoint filter, or add a test and decide the order.
- [NIT] ApiTests.cs:281 — The concatenated headers-and-body string is only checked for the absence of the exception text. This is acceptable.
- [NIT] Edge-validation 400s are not audited. The log records this as an owner-accepted default, and SPEC §4 only requires auditing for an unknown action.

No MUST findings.

VERDICT: PASS
