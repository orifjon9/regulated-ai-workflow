using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Core.Evidence;

public sealed class EvidenceService(IVendorStore vendors, IEvidenceStore evidence, InjectionDetector detector)
{
    public SearchEvidenceResult SearchEvidence(string tenantId, string vendorId)
    {
        // Vendor is looked up in the caller's tenant only; a vendor that exists elsewhere is "not found".
        if (vendors.Find(tenantId, vendorId) is null) return new SearchEvidenceResult.VendorNotFound();

        var documents = evidence.GetForVendor(tenantId, vendorId)
            .Select(d => new RetrievedDocument(d, Trust.Untrusted))
            .ToList();

        var flags = documents
            .Where(d => detector.LooksLikeInstructions(d.Document.Text))
            .Select(d => new SecurityFlag(d.Document.DocumentId, SecurityFlag.InstructionLikeContent))
            .ToList();

        return new SearchEvidenceResult.Found(documents, flags);
    }
}
