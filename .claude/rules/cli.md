---
paths:
  - "src/RegulatedWorkflow.Cli/**"
---
# CLI adapter rules

The CLI is a thin adapter and a local demo harness. No business logic; Core does every check.

- Same Core registration as the API: `AddRegulatedWorkflowCore()` on a `ServiceCollection`.
- Hand-parse arguments. No argument-parsing package.
- Commands:
  - `demo` — runs the scenarios in one process (in-memory state must persist across them), printing a
    one-line summary and the JSON response for each, then the tenant-a audit events and chain status.
  - `run --tenant --user --role --vendor [--action] [--approved-by] [--question] [--idempotency-key]`.
- Unknown command or missing flag → short usage text and exit code 2.
- Print JSON with the same serializer options as the API.
- The `--role` flag is a demo convenience, not an auth model. Say so in `--help`.
