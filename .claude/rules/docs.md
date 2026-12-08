---
paths:
  - "README.md"
  - "PRODUCTION_NOTES.md"
  - "THREAT_NOTES.md"
  - "AI_USAGE.md"
  - "docs/reviews/**"
---
# Writing rules for notes and reports

- Short. Bullets preferred. Plain words, no marketing tone, no filler.
- State facts you can point to: a file, a test, a command output. No invented numbers or claims.
- `AI_USAGE.md` content comes from the owner's own log. Draft wording only from what the owner tells you;
  never invent what the AI "got wrong" or what was "changed manually".
- `README.md` must let a reviewer run everything with three commands: `dotnet test`, run the API,
  run the CLI demo. Include one real request/response captured from the running API.
- Leave "Time spent" for the owner to fill.
