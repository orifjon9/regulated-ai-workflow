using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;

namespace RegulatedWorkflow.Core.Risk;

public sealed class RiskEvaluator(
    IRiskModel model,
    RiskPromptBuilder promptBuilder,
    RiskOutputParser parser,
    RiskRules rules)
{
    public const string ModelOutputInvalidCode = "model_output_invalid";
    private const int MaxSnippetChars = 200;

    public async Task<RiskAssessment> EvaluateRisk(
        Vendor vendor, SearchEvidenceResult.Found evidence, CancellationToken cancellationToken)
    {
        var retrievedIds = evidence.Documents.Select(d => d.Document.DocumentId).ToHashSet(StringComparer.Ordinal);

        string? raw;
        try
        {
            raw = await model.CompleteAsync(promptBuilder.Build(evidence.Documents), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // A failing model is no reason to fail open: same outcome as invalid output.
            raw = null;
        }

        var modelOutput = parser.Parse(raw, retrievedIds);
        var ruleResult = rules.Evaluate(vendor, evidence.Documents, evidence.Flags);

        // Invalid output counts as high. Risk can only go up from here (invariant 3).
        var modelRisk = modelOutput?.RiskLevel ?? RiskLevel.High;
        var finalRisk = RiskRules.Max(modelRisk, ruleResult.Risk);

        var reasons = new List<string>();
        if (modelOutput is null) reasons.Add(ModelOutputInvalidCode);
        reasons.AddRange(ruleResult.Reasons);
        if (modelOutput is not null) reasons.AddRange(modelOutput.Reasons);

        // Flagged documents are reported by ID in securityFlags only, never quoted as citations.
        var flagged = evidence.Flags.Select(f => f.DocumentId).ToHashSet(StringComparer.Ordinal);
        var citedIds = ruleResult.CitedDocumentIds.Concat(modelOutput?.CitedDocumentIds ?? [])
            .Where(id => !flagged.Contains(id))
            .Distinct();

        var byId = evidence.Documents.ToDictionary(d => d.Document.DocumentId, d => d.Document.Text, StringComparer.Ordinal);
        var citations = citedIds
            .Where(byId.ContainsKey)
            .Select(id => new Citation(id, Truncate(byId[id])))
            .ToList();

        return new RiskAssessment(
            finalRisk, reasons, ruleResult.MissingEvidence, citations, Recommendations.For(finalRisk), modelOutput is null);
    }

    private static string Truncate(string text) =>
        text.Length <= MaxSnippetChars ? text : text[..MaxSnippetChars];
}
