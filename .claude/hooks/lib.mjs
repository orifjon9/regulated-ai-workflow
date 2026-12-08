// Shared helpers for project hooks. Node built-ins only (no jq, no packages).
import { readFileSync, writeFileSync, appendFileSync, mkdirSync, readdirSync, existsSync } from 'node:fs';
import { join, relative, isAbsolute, resolve } from 'node:path';

export const root = process.env.CLAUDE_PROJECT_DIR || process.cwd();

export const REVIEWERS = new Set(['ticket-reviewer', 'plan-reviewer', 'security-reviewer']);
export const LOG_HEADING = '## Log';

export function readInput() {
  try {
    return JSON.parse(readFileSync(0, 'utf8') || '{}');
  } catch {
    return {};
  }
}

// Project-relative path with forward slashes. Paths outside the project start with "../".
export function rel(p) {
  const s = String(p ?? '');
  if (!s) return '';
  const abs = isAbsolute(s) ? s : resolve(root, s);
  return relative(root, abs).replaceAll('\\', '/');
}

// Local time "YYYY-MM-DD HH:mm" for human-readable ticket logs.
export function stamp(d = new Date()) {
  const p = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())} ${p(d.getHours())}:${p(d.getMinutes())}`;
}

export function statusOf(text) {
  const m = String(text ?? '').match(/^status:\s*([a-z_]+)/m);
  return m ? m[1] : null;
}

export function readTickets() {
  const dir = join(root, 'docs', 'tickets');
  if (!existsSync(dir)) return [];
  return readdirSync(dir)
    .filter((f) => /^T-\d{3}.*\.md$/.test(f))
    .map((f) => {
      const text = readFileSync(join(dir, f), 'utf8');
      return {
        file: `docs/tickets/${f}`,
        id: (text.match(/^id:\s*(\S+)/m) ?? [])[1] ?? f.slice(0, 5),
        title: ((text.match(/^title:\s*(.+)$/m) ?? [])[1] ?? '').trim(),
        status: statusOf(text) ?? 'unknown',
        tier: (text.match(/^tier:\s*(\S+)/m) ?? [])[1] ?? 'core',
      };
    })
    .sort((a, b) => a.id.localeCompare(b.id));
}

export function activeTicket() {
  const active = readTickets().filter((t) => t.status === 'in_progress');
  return active.length === 1 ? active[0] : null;
}

export function ticketById(id) {
  return readTickets().find((t) => t.id === id) ?? null;
}

// Append one entry to a ticket's "## Log" section (creates the section if missing).
// Hooks write the file directly, so the write guards don't apply to these entries.
export function appendTicketLog(ticket, actor, text) {
  if (!ticket) return;
  try {
    const path = join(root, ticket.file);
    let body = readFileSync(path, 'utf8');
    if (!body.includes(`\n${LOG_HEADING}`)) body = body.trimEnd() + `\n\n${LOG_HEADING}\n`;
    const line = `- ${stamp()} · ${actor} · ${String(text).replace(/\s+/g, ' ').trim()}`;
    body = body.trimEnd() + '\n' + line + '\n';
    writeFileSync(path, body);
  } catch {
    // Logging must never break a tool call.
  }
}

// Append one line to .claude/logs/tool-log.jsonl (git-ignored). Never logs file contents.
export function log(entry) {
  try {
    const dir = join(root, '.claude', 'logs');
    mkdirSync(dir, { recursive: true });
    appendFileSync(join(dir, 'tool-log.jsonl'), JSON.stringify({ ts: new Date().toISOString(), ...entry }) + '\n');
  } catch {
    // ignore
  }
}

// Exit 2 blocks the tool call; stderr is shown to Claude. Also recorded in the active ticket's log.
export function block(hook, reason, input) {
  const agent = input?.agent_type ?? 'claude';
  log({ event: 'blocked', hook, agent, tool: input?.tool_name ?? null, ticket: activeTicket()?.id ?? null, reason });
  appendTicketLog(activeTicket(), 'hook', `blocked ${agent} (${hook}): ${reason}`);
  process.stderr.write(
    `Blocked by project policy (${hook}): ${reason}\n` +
      'Do not look for a way around this. Stop and tell the owner what you were trying to do.\n',
  );
  process.exit(2);
}

// Small JSON state file under .claude/logs (git-ignored).
export function readState(name, fallback) {
  try {
    return JSON.parse(readFileSync(join(root, '.claude', 'logs', name), 'utf8'));
  } catch {
    return fallback;
  }
}
export function writeState(name, value) {
  try {
    mkdirSync(join(root, '.claude', 'logs'), { recursive: true });
    writeFileSync(join(root, '.claude', 'logs', name), JSON.stringify(value, null, 2));
  } catch {
    // ignore
  }
}
