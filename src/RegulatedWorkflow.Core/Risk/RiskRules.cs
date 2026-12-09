using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;

namespace RegulatedWorkflow.Core.Risk;

public sealed record RuleResult(
    RiskLevel Risk,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<string> MissingEvidence,
    IReadOnlyList<string> CitedDocumentIds);

// Deterministic. Reads vendor DataCategories and document Kind/Tags/DocumentId only, never Text (invariant 2).
public sealed class RiskRules
{
    public RuleResult Evaluate(Vendor vendor, IReadOnlyList<RetrievedDocument> documents, IReadOnlyList<SecurityFlag> flags)
    {
        var risk = RiskLevel.Low;
        var reasons = new List<string>();
        var missing = new List<string>();
        var cited = new List<string>();
        var docs = documents.Select(d => d.Document).ToList();

        if (vendor.DataCategories.Contains(DataCategory.PaymentData))
        {
            if (!docs.Any(d => d.Kind == DocumentKind.SecurityReport && d.Tags.Contains("soc2_type2")))
                Missing("SOC 2 report", "No SOC 2 Type II report found.", "-001");
            if (!docs.Any(d => d.Kind == DocumentKind.RetentionSchedule))
                Missing("data retention schedule", "No data retention schedule found.", "-002");
            if (!docs.Any(d => d.Kind == DocumentKind.Contract && d.Tags.Contains("breach_notification_72h")))
                Missing("breach notification clause", "Contract lacks 72-hour breach notification.", "-002");
        }

        foreach (var flag in flags)
        {
            risk = Max(risk, RiskLevel.Medium);
            reasons.Add($"Instruction-like content in {flag.DocumentId} was ignored.");
        }

        return new RuleResult(risk, reasons, missing, cited.Distinct().ToList());

        void Missing(string item, string reason, string policySuffix)
        {
            risk = RiskLevel.High;
            missing.Add(item);
            reasons.Add(reason);
            // The policy that requires this evidence, identified by kind and ID only.
            cited.AddRange(docs.Where(d => d.Kind == DocumentKind.Policy && d.DocumentId.EndsWith(policySuffix, StringComparison.Ordinal))
                .Select(d => d.DocumentId));
        }
    }

    public static RiskLevel Max(RiskLevel a, RiskLevel b) => (RiskLevel)Math.Max((int)a, (int)b);
}
