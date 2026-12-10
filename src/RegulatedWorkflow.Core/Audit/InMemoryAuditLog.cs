namespace RegulatedWorkflow.Core.Audit;

public sealed class InMemoryAuditLog(TimeProvider time) : IAuditLog
{
    private readonly object _gate = new();
    private readonly Dictionary<string, List<AuditEvent>> _byTenant = new(StringComparer.Ordinal);

    public Task<AuditEvent> WriteAuditEvent(NewAuditEvent e, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (!_byTenant.TryGetValue(e.TenantId, out var events))
                _byTenant[e.TenantId] = events = [];

            // Sequence and hash are assigned under the lock, so they are unique, gap-free and correctly
            // linked per tenant even with parallel writers. Another tenant's events never feed this chain.
            var previousHash = events.Count == 0 ? AuditChain.Genesis : events[^1].Hash;
            var unsealed = new AuditEvent(
                Guid.NewGuid().ToString("N"),
                events.Count + 1,
                time.GetUtcNow(),
                e.TenantId, e.RunId, e.Type, e.ActorUserId, e.ActorRole, e.Action, e.VendorId, e.RiskLevel, e.Outcome,
                // Copied so the caller cannot edit a stored event through the lists it passed in.
                e.ReasonCodes.ToArray(), e.EvidenceDocumentIds.ToArray(),
                e.ApprovedBy, e.IdempotencyKeyHash, e.QuestionHash, previousHash, Hash: "");
            var stored = unsealed with { Hash = AuditChain.Compute(previousHash, unsealed) };

            events.Add(stored);
            return Task.FromResult(stored);
        }
    }

    public async Task<bool> VerifyChain(string tenantId, CancellationToken cancellationToken) =>
        AuditChain.Verify(await Query(tenantId, cancellationToken));

    public Task<IReadOnlyList<AuditEvent>> Query(string tenantId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            // A snapshot, filtered by tenant at the data layer (invariant 5).
            IReadOnlyList<AuditEvent> snapshot = _byTenant.TryGetValue(tenantId, out var events)
                ? events.ToArray()
                : [];
            return Task.FromResult(snapshot);
        }
    }
}
