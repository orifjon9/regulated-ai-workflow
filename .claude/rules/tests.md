---
paths:
  - "tests/**"
---
# Test rules

- xUnit with plain `Assert`. Hand-written fakes (`ScriptedRiskModel`, `ThrowingAuditLog`,
  `CountingActionHandler`). No FluentAssertions, Moq or NSubstitute. (The write hook blocks them.)
- Deterministic: `FakeTimeProvider`, fixed inputs, no sleeps, no real clock.
- Name: `Method_Scenario_ExpectedResult`. One behaviour per test.
- Assert what must NOT happen as well as what must: handler not called, vendor status unchanged,
  no tenant-b document IDs, no raw text in audit.
- Every acceptance criterion of the current ticket has at least one test; list the mapping in your report.
- Never weaken, skip (`Skip =`) or delete a failing test to get green. Fix the code, or stop and explain
  why the test is wrong.
- Build Core in tests through one helper (e.g. `TestHost.Create(...)`) so each test stays short.
- API tests use `WebApplicationFactory<Program>` and set identity headers explicitly.
