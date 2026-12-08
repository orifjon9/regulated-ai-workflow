// SubagentStop hook: a reviewer may not finish without a clear VERDICT line, so every review ends in
// a decision the owner can act on. The verdict is recorded in the reviewed ticket's log.
import { readInput, REVIEWERS, log, ticketById, activeTicket, appendTicketLog } from './lib.mjs';

const input = readInput();
if (input.stop_hook_active === true) process.exit(0);
if (!REVIEWERS.has(input.agent_type)) process.exit(0);

const msg = String(input.last_assistant_message ?? '');
if (!msg) process.exit(0); // field not provided: don't block

const verdict = msg.match(/^VERDICT:\s*(PASS|FAIL|CHANGES REQUESTED)\b/m)?.[1];
if (!verdict) {
  log({ event: 'blocked', hook: 'check-reviewer-verdict', agent: input.agent_type });
  process.stderr.write(
    'Finish the review with the required report: per-criterion results with evidence, then a line\n' +
      '"VERDICT: PASS", "VERDICT: FAIL" or "VERDICT: CHANGES REQUESTED".\n',
  );
  process.exit(2);
}

// "# T-004 review 2" → that ticket; security/plan reviews → the ticket in progress, if any.
const head = msg.match(/^#\s*(T-\d{3})\s+review\s+(\d+)/m);
const kind = msg.match(/^#\s*(Security|Plan) review\s+(\d+)/im);
const ticket = head ? ticketById(head[1]) : activeTicket();
const report = head
  ? `docs/reviews/${head[1]}-review-${head[2]}.md`
  : kind ? `docs/reviews/${kind[1].toLowerCase()}-review-${kind[2]}.md` : 'docs/reviews/';
appendTicketLog(ticket, input.agent_type, `${head ? 'review ' + head[2] : (kind?.[1] ?? 'review') + ' review'}: VERDICT ${verdict} (${report})`);

log({ event: 'review_finished', agent: input.agent_type, ticket: ticket?.id ?? null, verdict });
process.exit(0);
