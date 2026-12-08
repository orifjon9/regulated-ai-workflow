// PostToolUse hook: one JSON line per tool call in .claude/logs/tool-log.jsonl (git-ignored).
// Records who (main or which agent), which tool, the active ticket and a short summary. Never contents.
// /status and the in_review activity summary in each ticket's log read it.
import { readInput, rel, log, activeTicket } from './lib.mjs';

const i = readInput();
const ti = i?.tool_input ?? {};
let summary = '';
if (i?.tool_name === 'Bash') summary = String(ti.command ?? '').slice(0, 200);
else if (ti.file_path) summary = rel(ti.file_path);
else summary = String(ti.subagent_type ?? ti.skill ?? ti.pattern ?? ti.url ?? '').slice(0, 200);

log({ event: 'tool', agent: i?.agent_type ?? 'main', tool: i?.tool_name ?? null, ticket: activeTicket()?.id ?? null, summary });
process.exit(0);
