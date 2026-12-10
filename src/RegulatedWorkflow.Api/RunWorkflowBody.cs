using System.ComponentModel.DataAnnotations;

namespace RegulatedWorkflow.Api;

// The body carries only what the caller is asking. Tenant, user and role are deliberately absent: they
// come from the identity headers, so a body can never choose whose data is read (invariant 5).
public sealed record RunWorkflowBody(
    [property: Required, StringLength(1000, MinimumLength = 1)] string Question,
    [property: Required, StringLength(64, MinimumLength = 1), RegularExpression("^[a-z0-9-]+$")] string VendorId,
    [property: StringLength(64, MinimumLength = 1)] string? RequestedAction = null,
    [property: StringLength(64, MinimumLength = 1)] string? ApprovedBy = null);
