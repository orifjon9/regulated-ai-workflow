using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Core.Stores;

// Every method takes tenantId and filters by it. There is deliberately no lookup by ID alone
// (invariant 5), and "other tenant" and "does not exist" both return null (invariant 11).

public interface IDirectoryStore
{
    User? Find(string tenantId, string userId);
}

public interface IVendorStore
{
    Vendor? Find(string tenantId, string vendorId);

    // Returns false when the vendor is not in this tenant. Atomic with respect to other updates.
    bool TryUpdateStatus(string tenantId, string vendorId, VendorStatus status);
}

public interface IEvidenceStore
{
    // Tenant policies (VendorId == null) plus this vendor's documents, all for this tenant only.
    IReadOnlyList<EvidenceDocument> GetForVendor(string tenantId, string vendorId);
}
