// Status line: active ticket, board counts and model, always visible under the prompt.
import { readFileSync } from 'node:fs';

let input = {};
try {
  input = JSON.parse(readFileSync(0, 'utf8') || '{}');
} catch { /* ignore */ }
process.env.CLAUDE_PROJECT_DIR ??= input?.workspace?.project_dir ?? input?.cwd ?? process.cwd();

const { readTickets } = await import('./hooks/lib.mjs');
const t = readTickets();
const count = (s) => t.filter((x) => x.status === s).length;
const active = t.find((x) => x.status === 'in_progress');
const parts = [
  active ? `▶ ${active.id} ${active.title}` : 'no ticket in progress',
  `review ${count('in_review')}`,
  `approved ${count('approved')}`,
  `done ${count('done')}/${t.length}`,
];
if (input?.model?.display_name) parts.push(input.model.display_name);
process.stdout.write(parts.join(' · '));
