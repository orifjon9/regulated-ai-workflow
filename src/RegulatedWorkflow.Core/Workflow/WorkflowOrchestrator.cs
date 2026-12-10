using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using RegulatedWorkflow.Core.Actions;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;
using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Core.Workflow;

// The brief's runWorkflow: one fixed pipeline. The model only advises; every decision here is deterministic
// code, and nothing executes unless the audit event that precedes it was written.
public sealed class WorkflowOrchestrator(
    EvidenceService evidence,
    RiskEvaluator risk,
    ApprovalGate gate,
    ActionExecutor executor,
    ActionRegistry registry,
    IVendorStore vendors,
    IAuditLog audit,
    WorkflowResponseValidator validator,
    ILogger<WorkflowOrchestrator> logger)
{
    // Caller-controlled strings only reach audit and logs when they look like an ID (\z, not $, so a
    // trailing newline cannot slip through). Anything else is replaced, never stored raw.
    private static readonly Regex IdShape =
        new(@"^[A-Za-z0-9._-]{1,64}\z", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    private sealed class RunState
    {
        public string Risk = "none";
        public string Action = "none";
        public string Outcome = "unknown";
        public string? Error;
    }

    public async Task<WorkflowResult> RunWorkflowAsync(WorkflowRequest request, CancellationToken cancellationToken)
    {
        var runId = Guid.NewGuid().ToString("N");
        var state = new RunState();
        WorkflowResult result;

        try
        {
            result = await RunCore(request, runId, state, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Fail closed. Only the exception type is kept: messages could carry content.
            state.Outcome = "failed";
            state.Error = ex.GetType().Name;
            result = new WorkflowResult.Failed(runId);
        }

        LogRun(request, runId, state);
        return result;
    }

    private async Task<WorkflowResult> RunCore(
        WorkflowRequest request, string runId, RunState state, CancellationToken ct)
    {
        var ids = new List<string>();
        var questionHash = request.Question is null ? null : AuditHashes.QuestionHash(request.Question);

        async Task Write(
            AuditEventType type, string? action, RiskLevel? riskLevel, string outcome,
            IReadOnlyList<string> codes, IReadOnlyList<string> docIds, string? approvedBy = null)
        {
            var stored = await audit.WriteAuditEvent(new NewAuditEvent(
                request.TenantId, runId, type, SafeId(request.UserId), request.Role, action,
                SafeId(request.VendorId), riskLevel, outcome, codes, docIds, approvedBy, null, questionHash), ct);
            ids.Add(stored.EventId);
        }

        async Task<WorkflowResult> Reject(RejectionKind kind, string code)
        {
            await Write(AuditEventType.WorkflowRejected, null, null, "rejected", [code], []);
            state.Outcome = "rejected_" + code;
            return new WorkflowResult.Rejected(runId, kind);
        }

        // No tenant or user means there is nothing to attribute an audit event to. Adapters answer 401 first.
        if (string.IsNullOrWhiteSpace(request.TenantId) || string.IsNullOrWhiteSpace(request.UserId))
        {
            state.Outcome = "rejected_invalid_request";
            return new WorkflowResult.Rejected(runId, RejectionKind.InvalidRequest);
        }

        if (!Validator.TryValidateObject(request, new ValidationContext(request), [], validateAllProperties: true)
            || !Enum.IsDefined(request.Role))
            return await Reject(RejectionKind.InvalidRequest, "invalid_request");

        // Unknown vendor and a vendor that exists only in another tenant take the same path (invariant 11).
        if (evidence.SearchEvidence(request.TenantId, request.VendorId) is not SearchEvidenceResult.Found found
            || vendors.Find(request.TenantId, request.VendorId) is not { } vendor)
            return await Reject(RejectionKind.VendorNotFound, "vendor_not_found");

        var assessment = await risk.EvaluateRisk(vendor, found, ct);
        state.Risk = Codes.Snake(assessment.FinalRisk);

        var docIds = found.Documents.Select(d => d.Document.DocumentId).ToList();
        var action = request.RequestedAction is null ? null : registry.Find(request.RequestedAction);
        state.Action = action?.Name ?? (request.RequestedAction is null ? "none" : "unknown");

        var evaluatedCodes = new List<string>();
        if (assessment.ModelOutputInvalid) evaluatedCodes.Add(RiskEvaluator.ModelOutputInvalidCode);
        if (found.Flags.Count > 0) evaluatedCodes.Add(SecurityFlag.InstructionLikeContent);
        if (assessment.MissingEvidence.Count > 0) evaluatedCodes.Add("missing_evidence");
        await Write(AuditEventType.WorkflowEvaluated, action?.Name, assessment.FinalRisk, "evaluated", evaluatedCodes, docIds);

        Task<WorkflowResult> Respond(ActionStatus status, bool? requiresApproval, StatusReason? reason)
        {
            state.Outcome = Codes.Snake(status);
            var response = new WorkflowResponse(
                runId, request.VendorId, assessment.FinalRisk, assessment.Recommendation, assessment.Reasons,
                assessment.Citations, assessment.MissingEvidence, found.Flags, requiresApproval, status, reason,
                IdempotentReplay: false, ids.ToArray());

            var problems = validator.Validate(response, found.Documents);
            if (problems.Count > 0)
            {
                state.Outcome = "response_invalid";
                state.Error = string.Join(",", problems);
                return Task.FromResult<WorkflowResult>(new WorkflowResult.Failed(runId));
            }
            return Task.FromResult<WorkflowResult>(new WorkflowResult.Completed(response));
        }

        if (request.RequestedAction is null)
            return await Respond(ActionStatus.NotRequested, null, null);

        var approvedBy = request.ApprovedBy is null ? null : SafeId(request.ApprovedBy);

        if (action is null)
        {
            // The unknown name is not stored: it is caller text.
            await Write(AuditEventType.ActionAttempted, null, assessment.FinalRisk, "unknown_action",
                ["unknown_action"], docIds, approvedBy);
            state.Outcome = "rejected_unknown_action";
            return new WorkflowResult.Rejected(runId, RejectionKind.UnknownAction);
        }

        var decision = gate.RequestOrVerifyApproval(request, action, assessment.FinalRisk);
        var gateStatus = decision.Outcome switch
        {
            GateOutcome.Authorized => (ActionStatus?)null,
            GateOutcome.BlockedPendingApproval => ActionStatus.BlockedPendingApproval,
            GateOutcome.ApprovalInvalid => ActionStatus.ApprovalInvalid,
            _ => ActionStatus.DeniedUnauthorized,
        };

        var attemptCodes = new List<string>();
        if (decision.Reason is { } gateReason) attemptCodes.Add(Codes.Snake(gateReason));
        if (decision is { Outcome: GateOutcome.Authorized, ApprovalRequired: false } && request.ApprovedBy is not null)
            attemptCodes.Add("approved_by_ignored");

        // Written BEFORE any execution. If this throws, the handler is never reached.
        await Write(AuditEventType.ActionAttempted, action.Name, assessment.FinalRisk,
            Codes.Snake(decision.Outcome), attemptCodes, docIds, approvedBy);

        if (gateStatus is { } blocked)
            return await Respond(blocked, decision.ApprovalRequired, decision.Reason);

        try
        {
            await executor.ExecuteMockAction(action, request, decision.VerifiedApprover, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            await Write(AuditEventType.ActionFailed, action.Name, assessment.FinalRisk, "failed",
                [Codes.Snake(StatusReason.HandlerError)], docIds, approvedBy);
            return await Respond(ActionStatus.Failed, decision.ApprovalRequired, StatusReason.HandlerError);
        }

        await Write(AuditEventType.ActionExecuted, action.Name, assessment.FinalRisk, "executed", [], docIds, approvedBy);
        return await Respond(ActionStatus.Executed, decision.ApprovalRequired, null);
    }

    private void LogRun(WorkflowRequest request, string runId, RunState state)
    {
        // IDs, codes and enum names only: no question, snippet or document text.
        if (state.Error is null)
            logger.LogInformation(
                "Workflow run {RunId} tenant={TenantId} vendor={VendorId} risk={Risk} action={Action} outcome={Outcome}",
                runId, SafeId(request.TenantId), SafeId(request.VendorId), state.Risk, state.Action, state.Outcome);
        else
            logger.LogWarning(
                "Workflow run {RunId} tenant={TenantId} vendor={VendorId} risk={Risk} action={Action} outcome={Outcome} error={Error}",
                runId, SafeId(request.TenantId), SafeId(request.VendorId), state.Risk, state.Action, state.Outcome, state.Error);
    }

    private static string SafeId(string? value) =>
        value is not null && IdShape.IsMatch(value) ? value : "invalid";
}
