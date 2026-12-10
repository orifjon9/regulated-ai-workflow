using System.Text.Json;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;

namespace RegulatedWorkflow.Core.Workflow;

// The SPEC section 4 response. Every field is produced by code from stores and rules, never copied from
// the model, except the model's validated reason sentences.
public sealed record WorkflowResponse(
    string RunId,
    string VendorId,
    RiskLevel RiskLevel,
    string Recommendation,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<Citation> Citations,
    IReadOnlyList<string> MissingEvidence,
    IReadOnlyList<SecurityFlag> SecurityFlags,
    bool? RequiresApproval,
    ActionStatus ActionStatus,
    StatusReason? StatusReason,
    bool IdempotentReplay,
    IReadOnlyList<string> AuditEventIds);

public enum RejectionKind { InvalidRequest, UnknownAction, VendorNotFound }

// Expected business outcomes are results, not exceptions. Adapters map them to HTTP:
// Completed -> 200 (even blocked, denied or invalid), Rejected -> 400 / 404, Failed -> generic 500.
public abstract record WorkflowResult
{
    private WorkflowResult() { }

    public sealed record Completed(WorkflowResponse Response) : WorkflowResult;

    public sealed record Rejected(string RunId, RejectionKind Kind) : WorkflowResult;

    // No detail on purpose: internals must not reach the caller.
    public sealed record Failed(string RunId) : WorkflowResult;
}

internal static class Codes
{
    public static string Snake<T>(T value) where T : struct, Enum =>
        JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
}
