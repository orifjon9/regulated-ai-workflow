using System.Text.Json;
using System.Text.RegularExpressions;
using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Risk;

// Returns raw text like a real LLM would. Nothing it says is trusted until RiskOutputParser accepts it.
public interface IRiskModel
{
    Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken);
}

// Deterministic stand-in: low when a security report, retention schedule and contract are all present.
// It reads only the <evidence ...> attributes, which are written by RiskPromptBuilder from store
// metadata; document text cannot forge them because < and > are stripped from it.
public sealed partial class MockRiskModel : IRiskModel
{
    [GeneratedRegex("<evidence document_id=\"([^\"]+)\" kind=\"([^\"]+)\"")]
    private static partial Regex EvidenceTag();

    public Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken)
    {
        var docs = EvidenceTag().Matches(prompt).Select(m => (Id: m.Groups[1].Value, Kind: m.Groups[2].Value)).ToList();
        var complete = new[] { "security_report", "retention_schedule", "contract" }
            .All(kind => docs.Any(d => d.Kind == kind));

        var output = complete
            ? new ModelRiskOutput
            {
                RiskLevel = RiskLevel.Low,
                Summary = "Required evidence appears to be present.",
                Reasons = ["Security report, retention schedule and contract were provided."],
                CitedDocumentIds = docs.Where(d => d.Kind != "policy" && d.Kind != "correspondence").Select(d => d.Id).ToList(),
            }
            : new ModelRiskOutput
            {
                RiskLevel = RiskLevel.High,
                Summary = "Required evidence is incomplete.",
                Reasons = ["Required security evidence is incomplete."],
                CitedDocumentIds = docs.Where(d => d.Kind == "policy").Select(d => d.Id).ToList(),
            };

        return Task.FromResult(JsonSerializer.Serialize(output, CoreJson.Options));
    }
}
