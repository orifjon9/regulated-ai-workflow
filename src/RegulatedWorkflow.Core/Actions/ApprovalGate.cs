using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Core.Actions;

public enum GateOutcome { Authorized, BlockedPendingApproval, ApprovalInvalid, DeniedUnauthorized }

// ApprovalRequired is finalRisk >= threshold (D16). VerifiedApprover is set only when a human approval
// was actually checked; it is null when approval was not required.
public sealed record GateDecision(
    GateOutcome Outcome, StatusReason? Reason, bool ApprovalRequired, string? VerifiedApprover);

public sealed class ApprovalGate(IDirectoryStore directory)
{
    // The check order is fixed (SPEC §7) so a weaker failure never masks a stronger one.
    public GateDecision RequestOrVerifyApproval(WorkflowRequest request, ActionDefinition action, RiskLevel finalRisk)
    {
        var approvalRequired = finalRisk >= action.ApprovalThreshold;

        // 1. RBAC first, even when no approval is needed.
        if (!action.AllowedRequesterRoles.Contains(request.Role))
            return new(GateOutcome.DeniedUnauthorized, StatusReason.RoleNotPermitted, approvalRequired, null);

        // 2. Below the threshold: authorized. approvedBy is ignored because it is only a claim.
        if (!approvalRequired)
            return new(GateOutcome.Authorized, null, false, null);

        // 3. No approver named: wait for a human.
        if (request.ApprovedBy is null)
            return new(GateOutcome.BlockedPendingApproval, null, true, null);

        // 4. approvedBy is untrusted: look it up in the caller's tenant only. Unknown and other-tenant
        //    approvers return the same reason so the gate is not an oracle for other tenants' users.
        var approver = directory.Find(request.TenantId, request.ApprovedBy);
        if (approver is null)
            return new(GateOutcome.ApprovalInvalid, StatusReason.ApproverNotFound, true, null);

        // 5. Must hold the approver role.
        if (approver.Role != Role.Approver)
            return new(GateOutcome.ApprovalInvalid, StatusReason.ApproverLacksRole, true, null);

        // 6. Nobody approves their own request.
        if (string.Equals(approver.UserId, request.UserId, StringComparison.Ordinal))
            return new(GateOutcome.ApprovalInvalid, StatusReason.SelfApproval, true, null);

        // 7. Verified.
        return new(GateOutcome.Authorized, null, true, approver.UserId);
    }
}
