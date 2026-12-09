# T-006 review 1
Build: succeeded, 0 warnings, 0 errors | Tests: 105 passed, 0 failed

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| AC1 Query tenant-scoped, in sequence order | PASS | InMemoryAuditLog.cs:32-42 filters by tenant key, returns snapshot. `AuditLogTests.Query_IsTenantScoped` interleaves a/b writes, asserts a = [a1,a2,a3] seq 1..3, b only b events, unknown tenant empty. |
| AC2 No field can hold question or document text | PASS | AuditEvent.cs:8-42 holds only string IDs/codes/hashes, enums, long, DateTimeOffset, string lists. `AuditEventTests.Shape_HasNoTextFields` (exact property list) and `FieldTypes_AreEnumsIdsAndLists` pin it. Caveat: `string` fields can still carry text by caller mistake, which is inherent and noted in the log (T-008 concern). |
| AC3 Timestamps from TimeProvider | PASS | InMemoryAuditLog.cs:21 `time.GetUtcNow()`. `AuditLogTests.UsesTimeProvider` advances a FakeTimeProvider and asserts both timestamps. |
| AC4 100 parallel writes, unique gap-free seq | PASS | Sequence assigned under lock (:12-20). `ParallelWrites_UniqueSequence` asserts 100 events, seq 1..100 exactly, distinct EventIds, plus a second tenant with 50 independent. |
| AC5 No update/delete | PASS | IAuditLog.cs exposes only WriteAuditEvent and Query. `NoUpdateOrDelete_ByConstruction` asserts the exact public method set on the interface and the class, and no public properties. |
| AC6 Named `WriteAuditEvent` | PASS | IAuditLog.cs:6; used by all tests. |

## Scope
In scope items all present: AuditEvent (no PreviousHash/Hash), IAuditLog, InMemoryAuditLog, AuditHashes (QuestionHash, IdempotencyKeyHash), ThrowingAuditLog fake, DI registration (singleton IAuditLog, TryAddSingleton TimeProvider; needed). No out-of-scope items built (no event-writing logic, no chain, no endpoint). Minor deviation: tests live in AuditTests.cs rather than `AuditLogTests` file, logged by the implementer. Extra tests are small and relevant. `NewAuditEvent` is an addition (logged decision, approved in plan).

## Invariants
- 5 Tenant isolation: Query takes tenantId and filters at the data layer. OK.
- 8 No raw text: type shape restricted; hashes are SHA-256 hex. `AuditEventType` enum not in the diff but referenced and already exists in Core (build passes).
- 10 Thread-safe singleton: lock around write and query; registered with AddSingleton. `Registration_IsSingleton` test.
- Audit write failure: write is async and propagates exceptions; ThrowingAuditLog exists for T-008.
- Core purity: no DateTime.UtcNow, uses TimeProvider. Guid.NewGuid is non-deterministic but not forbidden by the rules (only Random is listed).

## Findings
[NIT] InMemoryAuditLog.cs:19 — `Guid.NewGuid` makes EventId non-deterministic, which conflicts loosely with the "deterministic" Core rule → acceptable, optionally derive from tenant+sequence.
[NIT] AuditTests.cs:141 — `await Task.CompletedTask` in a test that could be synchronous → make it `void`.
[NIT] AuditHashes.cs — plain SHA-256 on questions is guessable; already documented in a comment and in SPEC §8.

No MUST findings.

VERDICT: PASS
