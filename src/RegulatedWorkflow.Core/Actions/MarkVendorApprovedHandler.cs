using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Core.Actions;

public sealed class MarkVendorApprovedHandler(IVendorStore vendors) : IActionHandler
{
    public Task<ActionResult> HandleAsync(
        WorkflowRequest request, string? verifiedApprover, CancellationToken cancellationToken)
    {
        // Tenant comes from the authenticated request, so another tenant's vendor can never be touched.
        if (!vendors.TryUpdateStatus(request.TenantId, request.VendorId, VendorStatus.Approved))
            throw new InvalidOperationException("vendor_not_found");

        return Task.FromResult(new ActionResult(request.VendorId, VendorStatus.Approved, verifiedApprover));
    }
}
