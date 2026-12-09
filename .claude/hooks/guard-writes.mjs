// PreToolUse hook for Edit, Write and MultiEdit.
// 1. Agents write only inside their own folder.
// 2. Tickets: Claude drafts and moves approved -> in_progress -> in_review. Only the owner approves,
//    requests changes or marks done. Approved tickets' content is frozen. "## Log" is append-only.
// 3. No code without exactly one ticket in_progress.
// 4. Core stays pure; no content in logs; tests are never skipped; only allowed packages.
import { readFileSync, existsSync } from 'node:fs';
import { readInput, block, rel, readTickets, statusOf, LOG_HEADING } from './lib.mjs';

const H = 'guard-writes';
const input = readInput();
const ti = input?.tool_input ?? {};
const agent = input?.agent_type ?? 'main';
const file = rel(ti.file_path);

if (!file) process.exit(0);
if (file.startsWith('../')) block(H, `Writing outside the project is not allowed (${ti.file_path}).`, input);
if (file.startsWith('.claude/')) block(H, 'The .claude folder holds the owner\'s controls. Propose the change; the owner edits it.', input);

// ---- reconstruct the file after this change --------------------------------
const edits = Array.isArray(ti.edits)
  ? ti.edits
  : typeof ti.new_string === 'string'
    ? [{ old_string: ti.old_string ?? '', new_string: ti.new_string, replace_all: ti.replace_all }]
    : [];
const current = existsSync(ti.file_path) ? readFileSync(ti.file_path, 'utf8') : null;
const newText = typeof ti.content === 'string' ? ti.content : edits.map((e) => String(e.new_string ?? '')).join('\n');
let after = null;
if (typeof ti.content === 'string') {
  after = ti.content;
} else if (current !== null) {
  after = current;
  for (const e of edits) {
    const o = String(e.old_string ?? '');
    const n = String(e.new_string ?? '');
    if (!o) continue;
    if (e.replace_all) after = after.split(o).join(n);
    else {
      const i = after.indexOf(o);
      if (i >= 0) after = after.slice(0, i) + n + after.slice(i + o.length);
    }
  }
}

// ---- 1. agent scopes ---------------------------------------------------------
const SCOPES = {
  'ticket-planner': ['docs/tickets/'],
  'plan-reviewer': ['docs/reviews/'],
  'ticket-reviewer': ['docs/reviews/'],
  'security-reviewer': ['docs/reviews/'],
  'test-writer': ['tests/'],
};
if (SCOPES[agent] && !SCOPES[agent].some((p) => file.startsWith(p))) {
  block(H, `The ${agent} agent may write only under ${SCOPES[agent].join(', ')}.`, input);
}
if (file.startsWith('docs/reviews/') && !SCOPES[agent]?.includes('docs/reviews/')) {
  block(H, 'Only reviewer agents write review reports. Run /review, /review-plan or /check.', input);
}

// ---- 2. tickets ----------------------------------------------------------------
const isTicket = /^docs\/tickets\/T-\d{3}.*\.md$/.test(file);
if (isTicket) {
  const before = statusOf(current);
  const next = statusOf(after);
  const ALLOWED = {
    null: ['draft'],
    draft: ['draft'],
    approved: ['approved', 'in_progress'],
    changes_requested: ['changes_requested', 'in_progress'],
    in_progress: ['in_progress', 'in_review'],
    in_review: ['in_review'],
    done: ['done'],
  };
  const allowed = ALLOWED[before] ?? [];
  if (!next || !allowed.includes(next)) {
    block(H, `Ticket status ${before ?? '(new)'} -> ${next ?? '(none)'} is not yours to make. Claude may: create drafts, edit drafts, set approved/changes_requested -> in_progress, and in_progress -> in_review. Only the owner sets approved, changes_requested and done.`, input);
  }
  // The "## Log" section is append-only for everyone, in every status: every existing entry must survive
  // unchanged and in order; only new "- …" lines may be added (hooks may have appended lines meanwhile,
  // so a new line landing just above them is fine).
  const logLines = (t) => {
    const s = String(t ?? '');
    const i = s.indexOf(`\n${LOG_HEADING}`);
    return i < 0 ? [] : s.slice(i + LOG_HEADING.length + 1).split('\n').map((l) => l.trimEnd()).filter(Boolean);
  };
  if (current !== null) {
    const was = logLines(current);
    const now = logLines(after);
    let j = 0;
    const added = [];
    for (const line of now) {
      if (j < was.length && line === was[j]) j++;
      else added.push(line);
    }
    if (j < was.length || added.some((l) => !l.startsWith('- '))) {
      block(H, `The ${LOG_HEADING} section of ${file} is append-only. Add new "- claude · …" lines at the end; never edit or remove existing entries.`, input);
    }
  }
  if (before && before !== 'draft') {
    // Content of a non-draft ticket is frozen. Allowed: the status line, ticking boxes,
    // and lines appended to "## Log".
    const norm = (t) =>
      String(t ?? '')
        .split(`\n${LOG_HEADING}`)[0]
        .replace(/^status:.*$/m, 'status:')
        .replace(/^(\s*-\s*)\[[ xX]\]/gm, '$1[ ]')
        .trimEnd();
    if (norm(current) !== norm(after)) {
      block(H, `${file} is ${before}; its scope and acceptance criteria are owner-approved and frozen. Propose changes in chat (or the owner moves it back to draft). You may still append to ${LOG_HEADING}.`, input);
    }
  }
  if (next === 'in_progress' && before !== 'in_progress') {
    const all = readTickets();
    const others = all.filter((t) => t.status === 'in_progress' && t.file !== file);
    if (others.length) block(H, `Only one ticket may be in progress. ${others.map((t) => t.id).join(', ')} is still in_progress.`, input);
    const tier = (String(after).match(/^tier:\s*(\S+)/m) ?? [])[1] ?? 'core';
    const openCore = all.filter((t) => t.tier === 'core' && t.status !== 'done' && t.file !== file);
    if (tier === 'stretch' && openCore.length) {
      block(H, `Core before stretch: ${openCore.map((t) => t.id).join(', ')} not done yet. The owner can re-tier a ticket if needed.`, input);
    }
  }
  process.exit(0);
}

// ---- 3. no code without a ticket in progress --------------------------------
const exempt = file.startsWith('docs/tickets/') || file.startsWith('docs/reviews/') ||
  ['docs/SPEC.md', 'docs/ARCHITECTURE.md', 'docs/DECISIONS.md', 'CLAUDE.md'].includes(file);
if (!exempt) {
  const active = readTickets().filter((t) => t.status === 'in_progress');
  if (active.length !== 1) {
    block(H, active.length === 0
      ? 'No ticket is in progress. Run /ticket T-xxx on an approved ticket first.'
      : `More than one ticket is in progress (${active.map((t) => t.id).join(', ')}). The owner must fix the board.`, input);
  }
}

// ---- 4. code rules ---------------------------------------------------------------
const fail = (why) => block(H, why, input);

if (/^src\/RegulatedWorkflow\.Core\/.*\.cs$/.test(file)) {
  const forbidden = [
    [/\bDateTime(Offset)?\.(Utc)?Now\b/, 'DateTime.Now/UtcNow: inject TimeProvider'],
    [/\bnew\s+Random\s*\(|\bRandom\.Shared\b/, 'Random: Core is deterministic'],
    [/\bHttpClient\b/, 'HttpClient: Core makes no network calls'],
    [/\busing\s+Microsoft\.AspNetCore\b/, 'ASP.NET Core: Core has no web dependency'],
    [/\bConsole\.\w+/, 'Console: adapters print, Core returns results'],
    [/\bEnvironment\.GetEnvironmentVariable\b/, 'environment variables: pass configuration in'],
    [/\b(File|Directory)\.\w+\s*\(/, 'file system access: Core is in-memory'],
    [/\bThread\.Sleep\b/, 'Thread.Sleep'],
  ];
  for (const [p, what] of forbidden) if (p.test(newText)) fail(`Core must stay pure: found ${what}. See CLAUDE.md and .claude/rules/core.md.`);
}

if (/^src\/.*\.cs$/.test(file)) {
  if (/\bLog(Information|Warning|Error|Debug|Trace|Critical)\s*\([^;]*\b(Question|Snippet|Text|Content)\b/.test(newText)) {
    fail('Safe logging: do not log question text, snippets or document content. Log IDs, codes and hashes.');
  }
}

if (/^tests\/.*\.cs$/.test(file)) {
  if (/\bSkip\s*=/.test(newText)) fail('Never skip a test. Fix the code, or stop and explain why the test is wrong.');
  if (/\busing\s+(FluentAssertions|Moq|NSubstitute|FakeItEasy)\b/.test(newText)) fail('Use plain xUnit Assert and hand-written fakes (CLAUDE.md "Stack").');
}

if (/\.(csproj|props|targets)$/.test(file)) {
  const ALLOWED_PKGS = /^(Microsoft\.AspNetCore\.Mvc\.Testing|Microsoft\.AspNetCore\.OpenApi|Microsoft\.Extensions\.DependencyInjection\.Abstractions|Microsoft\.Extensions\.TimeProvider\.Testing|Microsoft\.NET\.Test\.Sdk|xunit(\.v3)?(\.[\w.]+)?|xunit\.runner\.visualstudio|coverlet\.collector)$/;  const pkgs = [...newText.matchAll(/<PackageReference\s+Include="([^"]+)"/g)].map((x) => x[1]);
  const bad = pkgs.filter((p) => !ALLOWED_PKGS.test(p));
  if (bad.length) fail(`Package(s) not on the allow-list: ${bad.join(', ')}. Ask the owner; a new package needs a decision in docs/DECISIONS.md.`);
}

process.exit(0);
