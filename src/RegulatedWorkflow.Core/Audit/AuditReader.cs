using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Audit;

public abstract record AuditReadResult
{
    private AuditReadResult() { }

    public sealed record Denied : AuditReadResult;

    public sealed record Trail(IReadOnlyList<AuditEvent> Events, bool ChainValid) : AuditReadResult;
}

// The auditor check lives here, not in an adapter, so no adapter can forget it. The tenant is the
// caller's own tenant: there is no parameter for reading another one.
public sealed class AuditReader(IAuditLog audit)
{
    public async Task<AuditReadResult> Read(string tenantId, Role role, CancellationToken cancellationToken)
    {
        if (role != Role.Auditor) return new AuditReadResult.Denied();

        var events = await audit.Query(tenantId, cancellationToken);
        return new AuditReadResult.Trail(events, await audit.VerifyChain(tenantId, cancellationToken));
    }
}
