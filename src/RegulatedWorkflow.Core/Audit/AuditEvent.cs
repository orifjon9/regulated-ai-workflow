using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Audit;

// What the caller supplies. There is deliberately no field for question text, evidence snippets or
// document content: only IDs, enums, codes and hashes (invariant 8). EventId, Sequence and Timestamp are
// assigned by the log so a caller cannot forge ordering or time.
public sealed record NewAuditEvent(
    string TenantId,
    string RunId,
    AuditEventType Type,
    string ActorUserId,
    Role ActorRole,
    string? Action,
    string VendorId,
    RiskLevel? RiskLevel,
    string Outcome,
    IReadOnlyList<string> ReasonCodes,
    IReadOnlyList<string> EvidenceDocumentIds,
    string? ApprovedBy,           // the claimed approver id, not a verified fact
    string? IdempotencyKeyHash,
    string? QuestionHash);

// The stored event. PreviousHash and Hash link it into the tenant's chain (see AuditChain); only the log sets them.
public sealed record AuditEvent(
    string EventId,
    long Sequence,
    DateTimeOffset Timestamp,
    string TenantId,
    string RunId,
    AuditEventType Type,
    string ActorUserId,
    Role ActorRole,
    string? Action,
    string VendorId,
    RiskLevel? RiskLevel,
    string Outcome,
    IReadOnlyList<string> ReasonCodes,
    IReadOnlyList<string> EvidenceDocumentIds,
    string? ApprovedBy,
    string? IdempotencyKeyHash,
    string? QuestionHash,
    string PreviousHash,
    string Hash);
