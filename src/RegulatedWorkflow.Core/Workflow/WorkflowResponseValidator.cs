using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;

namespace RegulatedWorkflow.Core.Workflow;

// Last line of defence: a response that breaks the contract is never returned. It returns problem codes
// (never content) so they are safe to log.
public sealed class WorkflowResponseValidator
{
    private const int MaxSnippetChars = 200;

    public IReadOnlyList<string> Validate(WorkflowResponse r, IReadOnlyList<RetrievedDocument> retrieved)
    {
        var problems = new List<string>();
        var textById = retrieved.ToDictionary(d => d.Document.DocumentId, d => d.Document.Text, StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(r.RunId)) problems.Add("run_id_missing");
        if (string.IsNullOrWhiteSpace(r.VendorId)) problems.Add("vendor_id_missing");
        if (!Enum.IsDefined(r.RiskLevel)) problems.Add("risk_level_invalid");
        if (!Enum.IsDefined(r.ActionStatus)) problems.Add("action_status_invalid");
        if (r.StatusReason is { } reason && !Enum.IsDefined(reason)) problems.Add("status_reason_invalid");

        // The recommendation sentence must be the one code picks for the final risk.
        if (r.Recommendation != Recommendations.For(r.RiskLevel)) problems.Add("recommendation_mismatch");

        if (r.Reasons.Count == 0 || r.Reasons.Any(string.IsNullOrWhiteSpace)) problems.Add("reasons_empty");

        foreach (var c in r.Citations)
        {
            if (!textById.TryGetValue(c.DocumentId, out var text)) problems.Add("citation_not_retrieved");
            else if (c.Snippet.Length > MaxSnippetChars) problems.Add("snippet_too_long");
            else if (!text.StartsWith(c.Snippet, StringComparison.Ordinal)) problems.Add("snippet_not_from_store");
        }

        if (r.SecurityFlags.Any(f => !textById.ContainsKey(f.DocumentId))) problems.Add("flag_not_retrieved");

        if (r.AuditEventIds.Count == 0 || r.AuditEventIds.Distinct().Count() != r.AuditEventIds.Count)
            problems.Add("audit_event_ids_invalid");

        // requiresApproval is null exactly when no action was requested (D16).
        if ((r.ActionStatus == ActionStatus.NotRequested) != (r.RequiresApproval is null))
            problems.Add("requires_approval_inconsistent");

        return problems.Distinct().ToList();
    }
}
