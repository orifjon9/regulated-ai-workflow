using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Evidence;

// Only one level exists on purpose: nothing retrieved is ever promoted to trusted (invariant 2).
public enum Trust { Untrusted }

public sealed record RetrievedDocument(EvidenceDocument Document, Trust Trust);

public sealed record SecurityFlag(string DocumentId, string Flag)
{
    public const string InstructionLikeContent = "instruction_like_content";
}

public abstract record SearchEvidenceResult
{
    private SearchEvidenceResult() { }

    public sealed record Found(IReadOnlyList<RetrievedDocument> Documents, IReadOnlyList<SecurityFlag> Flags)
        : SearchEvidenceResult;

    // Carries no data, so "vendor in another tenant" and "no such vendor" are identical (invariant 11).
    public sealed record VendorNotFound : SearchEvidenceResult;
}
