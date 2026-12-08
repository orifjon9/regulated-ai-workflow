// Keeps each ticket's "## Log" complete without relying on Claude to remember.
// Runs on SessionStart, UserPromptSubmit and after every Edit/Write/MultiEdit.
//  - Status changes: attributed to Claude (or the agent) when its own edit changed the ticket,
//    otherwise to the owner ("detected"), e.g. approvals made in the owner's editor.
//  - Moving to in_review adds an activity summary from .claude/logs/tool-log.jsonl.
//  - Commits that mention a ticket ID (e.g. "Ticket: T-004") are logged on that ticket.
//  - Log lines written without a timestamp ("- claude · …") get one.
// On UserPromptSubmit/SessionStart, owner changes are also printed as context for Claude.
import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { execSync } from 'node:child_process';
import { readInput, readTickets, appendTicketLog, readState, writeState, rel, root, stamp, LOG_HEADING } from './lib.mjs';

const input = readInput();
const event = input?.hook_event_name ?? '';
const toolFile = event === 'PostToolUse' ? rel(input?.tool_input?.file_path) : null;
const toolActor = input?.agent_type ?? 'claude';

const saved = readState('ticket-state.json', null);
const first = saved === null;
const state = saved ?? { statuses: {}, commits: [], inProgressSince: {} };
state.statuses ??= {};
state.commits ??= [];
state.inProgressSince ??= {};
const context = [];

function stampLines(file) {
  const path = join(root, file);
  const text = readFileSync(path, 'utf8');
  const i = text.indexOf(`\n${LOG_HEADING}`);
  if (i < 0) return;
  const head = text.slice(0, i);
  const logPart = text.slice(i).replace(
    /^- (?!\d{4}-\d{2}-\d{2} \d{2}:\d{2} )((?:claude|owner|reviewer|hook|[\w-]+-(?:reviewer|planner|writer))\s*·)/gm,
    `- ${stamp()} · $1`,
  );
  if (head + logPart !== text) writeFileSync(path, head + logPart);
}

function activitySummary(id, since) {
  const p = join(root, '.claude', 'logs', 'tool-log.jsonl');
  if (!existsSync(p)) return 'activity: no tool log';
  let edits = 0, cmds = 0, blocked = 0, files = new Set();
  for (const line of readFileSync(p, 'utf8').split('\n')) {
    if (!line) continue;
    let e;
    try { e = JSON.parse(line); } catch { continue; }
    if (e.ticket !== id || (since && e.ts < since)) continue;
    if (e.event === 'blocked') blocked++;
    else if (e.event === 'tool' && /^(Edit|Write|MultiEdit)$/.test(e.tool)) { edits++; files.add(e.summary); }
    else if (e.event === 'tool' && e.tool === 'Bash') cmds++;
  }
  return `activity since in_progress: ${edits} edits across ${files.size} files, ${cmds} shell commands, ${blocked} blocked attempts`;
}

const tickets = readTickets();
for (const t of tickets) {
  stampLines(t.file);
  const prev = state.statuses[t.id];
  if (!first) {
    const actor = toolFile === t.file ? toolActor : 'owner';
    if (prev === undefined) {
      appendTicketLog(t, actor, `ticket created (${t.status})`);
    } else if (prev !== t.status) {
      if (t.status === 'in_progress') state.inProgressSince[t.id] = new Date().toISOString();
      let text = `status ${prev} → ${t.status}`;
      if (actor === 'owner') {
        text += ' (detected)';
        context.push(`${t.id}: owner changed status ${prev} → ${t.status}.`);
      }
      if (t.status === 'in_review') text += `; ${activitySummary(t.id, state.inProgressSince[t.id])}`;
      appendTicketLog(t, actor, text);
    }
  }
  state.statuses[t.id] = t.status;
}

// Commits that reference tickets.
try {
  const out = execSync('git log -n 100 --format=%h%x1f%s%x1f%b%x1e', { cwd: root, encoding: 'utf8', stdio: 'pipe' });
  for (const rec of out.split('\x1e').map((r) => r.trim()).filter(Boolean).reverse()) {
    const [sha, subject = '', body = ''] = rec.split('\x1f');
    if (state.commits.includes(sha)) continue;
    state.commits.push(sha);
    if (first) continue;
    const ids = [...new Set((subject + ' ' + body).match(/\bT-\d{3}\b/g) ?? [])];
    for (const id of ids) {
      const t = tickets.find((x) => x.id === id);
      if (t) {
        appendTicketLog(t, 'owner', `committed ${sha} "${subject.slice(0, 80)}"`);
        context.push(`${id}: owner committed ${sha}.`);
      }
    }
  }
  state.commits = state.commits.slice(-500);
} catch {
  // not a git repo yet
}

writeState('ticket-state.json', state);
if (context.length && event !== 'PostToolUse') process.stdout.write('Ticket log updates: ' + context.join(' ') + '\n');
process.exit(0);
