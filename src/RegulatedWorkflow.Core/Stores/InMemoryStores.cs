using System.Collections.Concurrent;
using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Stores;

public sealed class InMemoryDirectoryStore : IDirectoryStore
{
    private readonly Dictionary<(string, string), User> _users;

    public InMemoryDirectoryStore(IEnumerable<User> users) =>
        _users = users.ToDictionary(u => (u.TenantId, u.UserId));

    // Read-only after construction, so no locking is needed.
    public User? Find(string tenantId, string userId) =>
        _users.GetValueOrDefault((tenantId, userId));
}

public sealed class InMemoryVendorStore : IVendorStore
{
    private readonly ConcurrentDictionary<(string, string), Vendor> _vendors;

    public InMemoryVendorStore(IEnumerable<Vendor> vendors) =>
        _vendors = new(vendors.ToDictionary(v => (v.TenantId, v.VendorId)));

    public Vendor? Find(string tenantId, string vendorId) =>
        _vendors.GetValueOrDefault((tenantId, vendorId));

    public bool TryUpdateStatus(string tenantId, string vendorId, VendorStatus status)
    {
        var key = (tenantId, vendorId);
        while (_vendors.TryGetValue(key, out var current))
        {
            if (_vendors.TryUpdate(key, current with { Status = status }, current)) return true;
        }
        return false;
    }
}

public sealed class InMemoryEvidenceStore : IEvidenceStore
{
    private readonly IReadOnlyList<EvidenceDocument> _documents;

    public InMemoryEvidenceStore(IEnumerable<EvidenceDocument> documents) =>
        _documents = documents.ToList();

    // The tenant filter is applied first and unconditionally, so a vendorId that exists
    // in another tenant (e.g. vendor-x) can never pull that tenant's documents.
    public IReadOnlyList<EvidenceDocument> GetForVendor(string tenantId, string vendorId) =>
        _documents
            .Where(d => d.TenantId == tenantId && (d.VendorId is null || d.VendorId == vendorId))
            .ToList();
}
