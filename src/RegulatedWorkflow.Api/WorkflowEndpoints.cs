using System.Text.Json;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Api;

// Thin adapter: headers in, WorkflowRequest to Core, WorkflowResult out. No business rules live here.
public static class WorkflowEndpoints
{
    public static void MapWorkflowEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        app.MapPost("/api/workflows/run", async (
            RunWorkflowBody body,
            HttpRequest http,
            WorkflowOrchestrator orchestrator,
            CancellationToken cancellationToken) =>
        {
            // In production these come from validated JWT claims. Never from the body.
            if (!TryReadIdentity(http, out var tenantId, out var userId, out var role))
                return Problem(StatusCodes.Status401Unauthorized, "Authentication required.");

            var idempotencyKey = http.Headers.TryGetValue("Idempotency-Key", out var key) ? key.ToString() : null;

            var request = new WorkflowRequest(
                tenantId, userId, role, body.Question, body.VendorId, body.RequestedAction, body.ApprovedBy, idempotencyKey);

            return await orchestrator.RunWorkflowAsync(request, cancellationToken) switch
            {
                // Blocked, denied and invalid approvals are results, not errors (SPEC §4).
                WorkflowResult.Completed c => Results.Ok(c.Response),
                WorkflowResult.Rejected { Kind: RejectionKind.VendorNotFound } =>
                    Problem(StatusCodes.Status404NotFound, "Vendor not found."),
                WorkflowResult.Rejected { Kind: RejectionKind.UnknownAction } =>
                    Problem(StatusCodes.Status400BadRequest, "Unknown action."),
                WorkflowResult.Rejected => Problem(StatusCodes.Status400BadRequest, "Invalid request."),
                _ => Problem(StatusCodes.Status500InternalServerError, "The request could not be processed."),
            };
        });
    }

    // Fixed titles only: no run id, no echo of caller input and no exception text, so two different
    // not-found causes produce byte-identical bodies (invariant 11).
    private static IResult Problem(int status, string title) =>
        Results.Problem(statusCode: status, title: title, detail: null, type: null);

    private static bool TryReadIdentity(HttpRequest http, out string tenantId, out string userId, out Role role)
    {
        tenantId = http.Headers["X-Tenant-Id"].ToString();
        userId = http.Headers["X-User-Id"].ToString();
        role = default;

        return !string.IsNullOrWhiteSpace(tenantId)
            && !string.IsNullOrWhiteSpace(userId)
            && TryParseRole(http.Headers["X-User-Role"].ToString(), out role);
    }

    // Names only. Enum.TryParse would also accept numbers such as "1", which must not select a role.
    private static bool TryParseRole(string value, out Role role)
    {
        foreach (var candidate in Enum.GetValues<Role>())
        {
            if (string.Equals(JsonNamingPolicy.SnakeCaseLower.ConvertName(candidate.ToString()), value, StringComparison.OrdinalIgnoreCase))
            {
                role = candidate;
                return true;
            }
        }
        role = default;
        return false;
    }
}
