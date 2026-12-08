// PreToolUse hook for Bash.
// - git: read-only subcommands only (the owner does every git write).
// - reviewer agents: only read-only git plus dotnet build/test.
// - file changes must go through Edit/Write so the ticket and write guards apply.
// - no destructive deletes, secrets, publishing or piping downloads into a shell.
import { readInput, block, REVIEWERS } from './lib.mjs';

const H = 'guard-bash';
const input = readInput();
const cmd = String(input?.tool_input?.command ?? '');
const agent = input?.agent_type ?? 'main';

// ---- git: allow-list of read-only subcommands -------------------------------
const READ_ONLY_GIT = new Set([
  'status', 'diff', 'log', 'show', 'blame', 'rev-parse', 'ls-files', 'grep', 'shortlog', 'describe', 'branch',
]);
const READ_ONLY_BRANCH_FLAGS = new Set(['--show-current', '--list', '-a', '--all', '-r', '--remotes', '-v', '-vv', '--verbose']);

// `git` + optional global flags (-C dir, -c k=v, --no-pager, --git-dir=x) + subcommand + its args.
const gitCall = /(?:^|[\s;&|(`])git((?:\s+-[Cc]\s+\S+|\s+--?[\w-]+(?:=\S+)?)*)\s+([a-z][\w-]*)([^;&|\n`)]*)/g;
let m;
let sawGit = false;
while ((m = gitCall.exec(cmd)) !== null) {
  sawGit = true;
  const sub = m[2];
  const args = m[3].trim().split(/\s+/).filter(Boolean);
  if (!READ_ONLY_GIT.has(sub)) {
    block(H, `\`git ${sub}\` changes the repository. Only the owner runs git writes (add, commit, switch, stash, reset, push...). Use /handoff to prepare the commands for the owner.`, input);
  }
  if (sub === 'branch' && args.some((a) => !READ_ONLY_BRANCH_FLAGS.has(a))) {
    block(H, 'Creating, renaming or deleting branches is done by the owner. Read-only forms: git branch --show-current / --list / -a / -v.', input);
  }
  if (args.some((a) => /^--output(=|$)/.test(a))) {
    block(H, 'git --output writes a file. Read the output in the terminal instead.', input);
  }
}
if (/\bgit\b[^;&|\n]*--no-verify\b/.test(cmd)) block(H, 'Do not skip git hooks.', input);

// ---- reviewers: read-only shell -------------------------------------------
if (REVIEWERS.has(agent)) {
  const parts = cmd.split(/&&|\|\||;|\|/).map((s) => s.trim()).filter(Boolean);
  const ok = parts.every((p) => /^git\s/.test(p) || /^dotnet\s+(build|test)\b/.test(p) || /^(head|tail|wc|sort|grep)\b/.test(p));
  if (!ok || !parts.length) {
    block(H, `Reviewers may run only read-only git commands and dotnet build/test. Use the Read, Grep and Glob tools for files.`, input);
  }
}

// ---- file changes through the shell bypass the write guards ----------------
if (/(^|[^<>=!])>{1,2}\s*(?!\/dev\/null|&)\S+/.test(cmd) || /\btee\b|\bsed\s+-[a-zA-Z]*i|\bperl\s+-[a-zA-Z]*i/.test(cmd)) {
  block(H, 'Do not write files through the shell (>, >>, tee, sed -i). Use the Edit or Write tool so the ticket and write guards apply.', input);
}
if (/\b(mv|cp)\s+\S+\s+\S*(src|tests|docs|\.claude)\//.test(cmd)) {
  block(H, 'Do not move or copy files into the project with the shell. Use Write so the guards apply, or ask the owner.', input);
}

// ---- destructive and risky commands ----------------------------------------
const blocked = [
  [/\brm\s+-[a-zA-Z]*r[a-zA-Z]*f|\brm\s+-[a-zA-Z]*f[a-zA-Z]*r/, 'Recursive force delete is not allowed. Delete specific files, or ask the owner.'],
  [/\b(curl|wget)\b[^|]*\|\s*(sh|bash|zsh|pwsh)\b/, 'Piping downloads into a shell is not allowed.'],
  [/\bdotnet\s+nuget\s+push\b/, 'Publishing packages is not allowed.'],
  [/\bdotnet\s+user-secrets\b/, 'No secrets in this project.'],
  [/\bdotnet\s+format\b(?![^;&|\n]*--verify-no-changes)/, 'Run dotnet format only with --verify-no-changes. Fixes go through Edit.'],
  [/(^|[\s'"/=<>])\.env(\.[\w-]+)?(?=$|[\s'"<>;&|)])/, 'Do not read or write .env files.'],
  [/\.(pfx|p12|pem|key)\b/, 'Do not touch certificate or key files.'],
  [/\bchmod\b|\bchown\b/, 'Changing file permissions is done by the owner.'],
];
for (const [pattern, reason] of blocked) {
  if (pattern.test(cmd)) block(H, reason, input);
}

void sawGit;
process.exit(0);
