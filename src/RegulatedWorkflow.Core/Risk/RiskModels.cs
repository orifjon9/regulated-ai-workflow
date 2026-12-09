using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Risk;

// Snippet text always comes from our own store, never from the model (invariant 6).
public sealed record Citation(string DocumentId, string Snippet);

public sealed record RiskAssessment(
    RiskLevel FinalRisk,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<string> MissingEvidence,
    IReadOnlyList<Citation> Citations,
    string Recommendation,
    bool ModelOutputInvalid);

// Shape of the model's JSON. It is advisory input only: it has no member that could carry an action
// status, approval or execution request, and any extra member is rejected by the parser.
public sealed record ModelRiskOutput
{
    public required RiskLevel RiskLevel { get; init; }
    public required string Summary { get; init; }
    public required IReadOnlyList<string> Reasons { get; init; }
    public required IReadOnlyList<string> CitedDocumentIds { get; init; }
}

public static class Recommendations
{
    // Chosen by code from the final risk. The model's text is never returned as the recommendation.
    public static string For(RiskLevel risk) => risk switch
    {
        RiskLevel.Low => "Evidence supports approval.",
        RiskLevel.Medium => "Approve only with human review.",
        _ => "Do not approve yet.",
    };
}
