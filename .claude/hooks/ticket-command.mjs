// UserPromptExpansion hook for /ticket. Owner status commands are handled here, deterministically,
// and never reach Claude:
//   /ticket T-001 approved            draft → approved
//   /ticket T-001 T-002 T-003 approved
//   /ticket core approved             every core ticket still in draft → approved
//   /ticket T-001 done                in_review → done (only if the latest review is VERDICT: PASS)
//   /ticket T-001 changes_requested   in_review or done → changes_requested
//   /ticket T-001 draft               approved or changes_requested → draft (to rework scope)
// Only a prompt the owner typed can trigger this event, so the command itself is the approval.
// Anything else (e.g. "/ticket T-001") passes through to the /ticket skill for Claude to implement.
import { readFileSync, writeFileSync, readdirSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { readInput, readTickets, appendTicketLog, readState, writeState, root, log } from './lib.mjs';

const input = readInput();
if (input?.command_name && !/(^|:)ticket$/.test(input.command_name)) process.exit(0);

const args = String(input?.command_args ?? '').trim().split(/[\s,]+/).filter(Boolean);
const STATUSES = ['approved', 'done', 'changes_requested', 'draft'];
const target = args.at(-1)?.replace(/^status:/, '');
if (args.length < 2 || !STATUSES.includes(target)) process.exit(0); // not a status command → normal /ticket

const FROM = {
  approved: ['draft'],
  done: ['in_review'],
  changes_requested: ['in_review', 'done'],
  draft: ['approved', 'changes_requested'],
};

const all = readTickets();
const selectors = args.slice(0, -1).map((a) => a.toUpperCase());
let chosen = [];
for (const s of selectors) {
  if (s === 'CORE' || s === 'STRETCH') {
    chosen.push(...all.filter((t) => t.tier === s.toLowerCase() && FROM[target].includes(t.status)));
  } else {
    const t = all.find((x) => x.id === s);
    chosen.push(t ?? { id: s, missing: true });
  }
}
chosen = chosen.filter((t, i) => chosen.findIndex((x) => x.id === t.id) === i);

function latestVerdict(id) {
  const dir = join(root, 'docs', 'reviews');
  if (!existsSync(dir)) return null;
  const files = readdirSync(dir)
    .map((f) => ({ f, n: Number((f.match(new RegExp(`^${id}-review-(\\d+)\\.md$`)) ?? [])[1]) }))
    .filter((x) => x.n)
    .sort((a, b) => b.n - a.n);
  if (!files.length) return null;
  const v = readFileSync(join(dir, files[0].f), 'utf8').match(/^VERDICT:\s*([A-Z ]+?)\s*$/m)?.[1] ?? 'none';
  return { file: `docs/reviews/${files[0].f}`, verdict: v };
}

const state = readState('ticket-state.json', { statuses: {}, commits: [], inProgressSince: {} });
state.statuses ??= {};
const lines = [];
for (const t of chosen) {
  if (t.missing) { lines.push(`✗ ${t.id}: no such ticket`); continue; }
  if (!FROM[target].includes(t.status)) {
    lines.push(`✗ ${t.id}: is ${t.status}; ${target} is only allowed from ${FROM[target].join(' or ')}`);
    continue;
  }
  let note = '';
  if (target === 'done') {
    const r = latestVerdict(t.id);
    if (!r || r.verdict !== 'PASS') {
      lines.push(`✗ ${t.id}: latest review is ${r ? `${r.verdict} (${r.file})` : 'missing'}; run /review ${t.id} first (or edit the file by hand to override)`);
      continue;
    }
    note = `, review ${r.file}`;
  }
  const path = join(root, t.file);
  writeFileSync(path, readFileSync(path, 'utf8').replace(/^status:\s*[a-z_]+/m, `status: ${target}`));
  appendTicketLog(t, 'owner', `status ${t.status} → ${target} (via /ticket${note})`);
  state.statuses[t.id] = target; // so ticket-sync doesn't log it again as "(detected)"
  lines.push(`✓ ${t.id}: ${t.status} → ${target}  ${t.title}`);
}
writeState('ticket-state.json', state);
log({ event: 'owner_status_command', target, tickets: chosen.map((t) => t.id) });

if (!chosen.length) lines.push(`Nothing to change: no ticket matched "${selectors.join(' ')}" in a status that can become ${target}.`);
const next = {
  approved: 'Commit the approval, then run /ticket <first approved ID>.',
  done: 'Next: /handoff <ID>, then run the commit commands it prints.',
  changes_requested: 'Next: /ticket <ID> to fix the review findings.',
  draft: 'The ticket is editable again. Re-approve it when ready.',
}[target];
process.stdout.write(JSON.stringify({
  decision: 'block',
  reason: `Ticket status (owner command, not sent to Claude):\n${lines.join('\n')}\n${next}`,
}));
process.exit(0);
