---
id: T-012
title: README, production notes, threat notes, AI usage
status: draft
tier: core
depends_on: [T-011]
spec: ["Brief: required written notes, evaluation rubric", "SPEC §10", ".claude/rules/docs.md"]
estimate: 10m
---
## Goal
The four required written deliverables, short and factual, and honest about what was built within the time box.

## In scope
- `README.md`: what it is; prerequisites (.NET 10 SDK); `dotnet test`; run the API; one real request/response
  captured from the running API; scenario table; project layout; a 5-line **Trust boundary** section linking to
  `docs/ARCHITECTURE.md`; a **Scope and time** section: what is in the core build, what is stretch, time spent (owner).
- `PRODUCTION_NOTES.md`: auth, tenant isolation, audit storage, observability, retries/idempotency, rate limiting,
  legal/compliance (the brief's list) **plus scaling** (the rubric), and a short ".NET specifics" list.
- `THREAT_NOTES.md`: top 3 risks with mitigation today and in production; one line on identity headers being a
  stand-in for real auth.
- `AI_USAGE.md`: wording help only; content from the owner's log and the ticket logs (owner supplies it in the plan step).

## Out of scope
- Inventing AI_USAGE content. Marketing language. Describing stretch features as built when they aren't.

## Acceptance criteria
- [ ] AC1 — a reviewer can run everything with the README commands on a fresh clone.
- [ ] AC2 — PRODUCTION_NOTES covers all eight topics (seven from the brief + scaling), in bullets.
- [ ] AC3 — THREAT_NOTES names exactly three risks, each with "today" and "production" mitigations.
- [ ] AC4 — README has the Trust boundary section and the Scope and time section.
- [ ] AC5 — AI_USAGE contains only facts the owner provided: tools, useful prompts, what AI got wrong, what was changed manually.
- [ ] AC6 — every file is under ~80 lines.

## Tests
- Owner runs the README commands on a fresh clone → AC1
- Reading against the brief and rubric → AC2–AC6

## Log
- 2026-12-08 07:30 · claude · drafted from docs/SPEC.md and the brief
