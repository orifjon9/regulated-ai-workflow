namespace RegulatedWorkflow.Core.Audit;

// Append-only by construction: no update, no delete. A failure to write must abort the caller's action.
public interface IAuditLog
{
    Task<AuditEvent> WriteAuditEvent(NewAuditEvent auditEvent, CancellationToken cancellationToken);

    // Only this tenant's events, in sequence order.
    Task<IReadOnlyList<AuditEvent>> Query(string tenantId, CancellationToken cancellationToken);

    // Recomputes this tenant's hash chain. An empty log is valid.
    Task<bool> VerifyChain(string tenantId, CancellationToken cancellationToken);
}
