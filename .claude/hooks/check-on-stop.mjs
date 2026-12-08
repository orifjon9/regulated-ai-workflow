// Stop hook: if C#/project files changed, `dotnet build` and `dotnet test` must pass before Claude
// finishes its turn. Exit 2 sends the failure back so Claude keeps working.
// Skips when nothing changed since the last green run (fingerprint in .claude/logs/last-green.txt).
import { execSync } from 'node:child_process';
import { readdirSync, readFileSync, writeFileSync, existsSync, statSync, mkdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { join } from 'node:path';
import { readInput, root, log, activeTicket, appendTicketLog } from './lib.mjs';

const input = readInput();
if (input.stop_hook_active === true) process.exit(0);
if (!readdirSync(root).some((f) => /\.slnx?$/.test(f))) process.exit(0);

const run = (cmd, timeout = 280_000) => execSync(cmd, { cwd: root, stdio: 'pipe', encoding: 'utf8', timeout });

let status = '';
try {
  // Ignore .claude/ and docs/ (hook logs and ticket logs change every turn; they aren't code).
  status = run('git status --porcelain -uall', 20_000)
    .split('\n')
    .filter((l) => l && !/\s(\.claude|docs)\//.test(l))
    .join('\n');
} catch {
  process.exit(0);
}
const codeChanged = status
  .split('\n')
  .some((l) => /\.(cs|csproj|slnx?|props|targets|json|http)$/.test(l.trim()) && !/\.claude\//.test(l));
if (!codeChanged) process.exit(0);

// Fingerprint the working tree so an unchanged tree isn't rebuilt every turn.
let diff = '';
try { diff = run("git diff HEAD -- . ':(exclude).claude' ':(exclude)docs'", 20_000); } catch { try { diff = run("git diff -- . ':(exclude).claude' ':(exclude)docs'", 20_000); } catch { /* ignore */ } }
const untracked = status.split('\n').filter((l) => l.startsWith('??')).map((l) => {
  const p = join(root, l.slice(3).trim());
  return existsSync(p) ? `${p}:${statSync(p).mtimeMs}` : p;
});
const fingerprint = createHash('sha256').update(status + diff + untracked.join('|')).digest('hex');
const greenFile = join(root, '.claude', 'logs', 'last-green.txt');
if (existsSync(greenFile) && readFileSync(greenFile, 'utf8').trim() === fingerprint) process.exit(0);

for (const cmd of ['dotnet build --nologo -v q -clp:ErrorsOnly', 'dotnet test --no-build --nologo -v q']) {
  try {
    run(cmd);
  } catch (err) {
    const out = `${err.stdout ?? ''}${err.stderr ?? ''}`.trim().split('\n').slice(-40).join('\n');
    log({ event: 'stop_check_failed', cmd, ticket: activeTicket()?.id ?? null });
    const summary = out.split('\n').reverse().find((l) => /fail|error/i.test(l)) ?? 'see output';
    appendTicketLog(activeTicket(), 'hook', `end-of-turn check failed: \`${cmd.split(' ').slice(0, 2).join(' ')}\` — ${summary.trim().slice(0, 160)}`);
    process.stderr.write(`\`${cmd}\` failed. Fix it before finishing (never by weakening or skipping tests):\n${out}\n`);
    process.exit(2);
  }
}

mkdirSync(join(root, '.claude', 'logs'), { recursive: true });
writeFileSync(greenFile, fingerprint + '\n');
log({ event: 'stop_check_passed', ticket: activeTicket()?.id ?? null });
appendTicketLog(activeTicket(), 'hook', 'end-of-turn check passed: dotnet build and dotnet test green');
process.exit(0);
