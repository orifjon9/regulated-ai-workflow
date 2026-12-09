using System.ComponentModel.DataAnnotations;

namespace RegulatedWorkflow.Core.Domain;

public sealed record Tenant(string TenantId, string Name);

public sealed record User(string TenantId, string UserId, Role Role);

public sealed record Vendor(
    string TenantId,
    string VendorId,
    string Name,
    IReadOnlySet<DataCategory> DataCategories,
    VendorStatus Status);

// Tags are structured metadata set at ingestion. Rules read Kind/Tags, never Text (invariant 2).
public sealed record EvidenceDocument(
    string DocumentId,
    string TenantId,
    string? VendorId,
    DocumentKind Kind,
    DocumentSource Source,
    string Title,
    string Text,
    IReadOnlySet<string> Tags);

// TenantId, UserId and Role are the authenticated principal supplied by the adapter, not the request body.
// The vendor is an explicit input rather than parsed from the question (D15).
public sealed record WorkflowRequest(
    string TenantId,
    string UserId,
    Role Role,
    [property: Required, StringLength(1000, MinimumLength = 1)] string Question,
    [property: Required, StringLength(64, MinimumLength = 1), RegularExpression("^[a-z0-9-]+$")] string VendorId,
    [property: StringLength(64, MinimumLength = 1)] string? RequestedAction = null,
    [property: StringLength(64, MinimumLength = 1)] string? ApprovedBy = null,
    [property: StringLength(128, MinimumLength = 1)] string? IdempotencyKey = null);
