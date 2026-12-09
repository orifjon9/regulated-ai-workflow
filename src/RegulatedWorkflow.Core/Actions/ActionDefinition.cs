using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Actions;

// Approval is required when finalRisk >= ApprovalThreshold.
public sealed record ActionDefinition(
    string Name,
    RiskLevel ApprovalThreshold,
    IReadOnlySet<Role> AllowedRequesterRoles,
    IActionHandler Handler);

// ApprovedBy is the VERIFIED approver (from the gate), never the request's untrusted claim.
public sealed record ActionResult(string VendorId, VendorStatus Status, string? ApprovedBy);

public interface IActionHandler
{
    // Only called after the gate authorized the action. Exceptions propagate to the orchestrator.
    Task<ActionResult> HandleAsync(WorkflowRequest request, string? verifiedApprover, CancellationToken cancellationToken);
}
