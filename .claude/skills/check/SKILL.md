---
name: check
description: Security review of all uncommitted changes against the CLAUDE.md invariants, in a fresh context. Writes docs/reviews/security-review-N.md. Usage /check
disable-model-invocation: true
context: fork
agent: security-reviewer
background: false
---
Review all uncommitted changes in this repository for security, following your checklist.

1. `git status --porcelain` and `git diff HEAD`; read every untracked file listed.
2. Read the code each change calls into, not just the diff lines.
3. Run `dotnet build` and `dotnet test`.
4. Write the report to `docs/reviews/security-review-N.md` (N = next free number) in your output format,
   and return the same report as your final message, ending with the VERDICT line.
5. Fix nothing. The owner decides which findings to turn into ticket work.
