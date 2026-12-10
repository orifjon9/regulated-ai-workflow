namespace RegulatedWorkflow.Core.Domain;

// Closed sets. They serialize as snake_case strings via CoreJson.Options (integers rejected).

public enum Role { Viewer, Analyst, Approver, Auditor }

// Explicit ordinals: RiskLevel is compared with max(), so the order is part of the security logic.
public enum RiskLevel { Low = 0, Medium = 1, High = 2 }

public enum DocumentKind { Policy, Contract, SecurityReport, RetentionSchedule, Correspondence }

public enum DocumentSource { Internal, VendorSupplied }

public enum ActionStatus { NotRequested, BlockedPendingApproval, ApprovalInvalid, DeniedUnauthorized, Executed, Failed }

// Serializes as the SPEC §4 status reason codes (role_not_permitted, self_approval, ...).
public enum StatusReason { RoleNotPermitted, SelfApproval, ApproverNotFound, ApproverLacksRole, HandlerError }

public enum AuditEventType
{
    WorkflowEvaluated,
    WorkflowRejected,
    ActionAttempted,
    ActionExecuted,
    ActionFailed,
    ActionReplayed,
}

public enum DataCategory { PaymentData }

public enum VendorStatus { PendingReview, Approved }
