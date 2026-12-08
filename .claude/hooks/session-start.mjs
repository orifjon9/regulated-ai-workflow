// SessionStart hook: plain stdout becomes context for Claude.
// Shows the ticket board, git state and the working rules, so every session starts oriented.
import { execSync } from 'node:child_process';
import { readTickets, root, log } from './lib.mjs';

const tickets = readTickets();
const by = (s) => tickets.filter((t) => t.status === s);
const ORDER = ['in_progress', 'in_review', 'changes_requested', 'approved', 'draft', 'done'];

const lines = ['## Project state (from .claude/hooks/session-start.mjs)'];
if (!tickets.length) {
  lines.push('No tickets yet in docs/tickets. Nothing may be implemented until tickets exist and the owner approves them.');
} else {
  lines.push('Ticket board: ' + ORDER.map((s) => `${by(s).length} ${s}`).join(', '));
  for (const s of ['in_progress', 'in_review', 'changes_requested']) {
    for (const t of by(s)) lines.push(`- ${t.id} [${s}] ${t.title}`);
  }
  const next = by('approved')[0];
  if (next) lines.push(`Next approved ticket: ${next.id} ${next.title}`);
}

try {
  const branch = execSync('git branch --show-current', { cwd: root, encoding: 'utf8', stdio: 'pipe' }).trim();
  const dirty = execSync('git status --porcelain', { cwd: root, encoding: 'utf8', stdio: 'pipe' }).split('\n').filter(Boolean).length;
  lines.push(`Git: branch ${branch || '(detached)'}, ${dirty} uncommitted file(s). Only the owner commits.`);
} catch {
  lines.push('Git: not a repository yet.');
}

lines.push(
  'Rules: tickets first; one ticket in_progress at a time; plan, then wait for the owner\'s OK;',
  'git is read-only for you; the owner approves tickets, marks them done and commits.',
  'Each ticket keeps an append-only "## Log": add "- claude · …" lines for the approved plan, decisions,',
  'deviations and your final summary. Hooks log status changes, blocks, checks, verdicts and commits.',
  'Commands: /status, /ticket T-xxx, /review T-xxx, /check, /handoff T-xxx, /plan-tickets, /review-plan, /spec-change.',
);

log({ event: 'session_start', source: process.env.CLAUDE_CODE_ENTRYPOINT ?? null });
process.stdout.write(lines.join('\n') + '\n');
process.exit(0);
