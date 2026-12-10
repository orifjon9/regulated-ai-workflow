# Repository protection (owner checklist)

Goal: nothing reaches `main`, and no workflow, rule or hook changes, without the owner's approval.

Files in the repo cannot enforce this alone. `.github/CODEOWNERS` only takes effect when the ruleset below
requires code owner review. Every item here is a GitHub setting, applied by the owner. Claude does not change them.

## 1. Ruleset on `main`
Settings → Rules → Rulesets → New branch ruleset. Target: default branch, enforcement **Active**.

- [ ] Restrict deletions
- [ ] Block force pushes
- [ ] Require a pull request before merging, with **1** approval
- [ ] Require review from Code Owners
- [ ] Dismiss stale pull request approvals when new commits are pushed
- [ ] Require approval of the most recent reviewable push
- [ ] Require status checks to pass: `build-and-test` (from `.github/workflows/ci.yml`)
- [ ] Require branches to be up to date before merging
- [ ] Bypass list: **the owner only**

Notes:
- The status check name appears in the list only after the workflow has run once. Push, wait for a run, then add it.
- On a solo repository GitHub does not let an author approve their own pull request. The owner bypass is what lets
  the owner merge their own work. Everyone else needs the owner's approval.
- Only the owner's approval counts. `CODEOWNERS` has `* @orifjon9`, so with "Require review from Code Owners"
  on, an approval from anyone else does not satisfy the rule. Do not add collaborators with write access;
  outside contributors work through forks.
- The two approval settings close a gap: without them, a pull request could be approved and then changed by a
  later push that still merges. With them, the last commit must be approved by someone other than its pusher.
  The owner's own pull requests are unaffected, because the owner bypasses the ruleset.

## 2. Actions
Settings → Actions → General.

- [ ] Actions permissions: allow actions created by GitHub only (`ci.yml` uses `actions/checkout` and `actions/setup-dotnet`)
- [ ] Fork pull request workflows: **Require approval for all outside collaborators**
- [ ] Workflow permissions: **Read repository contents and packages permissions**
- [ ] Do not allow Actions to create or approve pull requests

## 3. Code security
Settings → Advanced Security (Code security).

- [ ] Private vulnerability reporting: enabled (`SECURITY.md` points to it)
- [ ] Dependabot alerts: enabled
- [ ] Secret scanning and push protection: enabled

## 4. Features not needed
Settings → General → Features.

- [ ] Wiki off
- [ ] Projects off
- [ ] Discussions off

## 5. Verify
After applying the settings, with a second account or a collaborator without bypass:

- [ ] `git push origin main` directly is refused
- [ ] A pull request cannot be merged without the owner's approval
- [ ] A pull request approved by anyone other than the owner cannot be merged
- [ ] After the owner approves, a new push to the pull request removes the approval until the owner approves again
- [ ] A pull request that changes `.github/` or `.claude/` asks the owner for a code owner review
- [ ] A pull request from a fork does not run the workflow until the owner approves it

Record the result in the T-018 ticket log.
