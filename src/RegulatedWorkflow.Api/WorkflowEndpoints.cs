using System.Text.Json;
using System.Text.RegularExpressions;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Api;

// Thin adapter: headers in, WorkflowRequest to Core, WorkflowResult out. No business rules live here.
public static partial class WorkflowEndpoints
{
    public static void MapWorkflowEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        // Identity comes from headers only; Core decides who may read (auditor) and which tenant (the caller's).
        app.MapGet("/api/audit", async (HttpRequest http, AuditReader reader, CancellationToken cancellationToken) =>
        {
            if (!TryReadIdentity(http, out var tenantId, out _, out var role))
                return Problem(StatusCodes.Status401Unauthorized, "Authentication required.");

            return await reader.Read(tenantId, role, cancellationToken) switch
            {
                AuditReadResult.Trail t => Results.Ok(new { chainValid = t.ChainValid, events = t.Events }),
                _ => Problem(StatusCodes.Status403Forbidden, "Forbidden."),
            };
        });

        app.MapPost("/api/workflows/run", async (
            RunWorkflowBody body,
            HttpRequest http,
            WorkflowOrchestrator orchestrator,
            CancellationToken cancellationToken) =>
        {
            // Already verified by RequireIdentity before the body was bound; this is only a safety net.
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

    // Runs before body binding, so a caller with no valid identity gets 401 whatever the body looks like.
    // Without it, a bad body would answer 400 first and reveal validation details to an unauthenticated caller.
    public static IApplicationBuilder RequireIdentity(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            // Routing ignores case and accepts one trailing slash, so this match must too.
            if (context.Request.Path.StartsWithSegments(RunPath, StringComparison.OrdinalIgnoreCase, out var rest)
                && (rest.Value is null or "" or "/")
                && HttpMethods.IsPost(context.Request.Method)
                && !TryReadIdentity(context.Request, out _, out _, out _))
            {
                await Problem(StatusCodes.Status401Unauthorized, "Authentication required.").ExecuteAsync(context);
                return;
            }
            await next(context);
        });

    private const string RunPath = "/api/workflows/run";

    // IDs become audit keys, so their shape and length are bounded here: an arbitrary header value would
    // otherwise create an unbounded number of per-tenant audit lists.
    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}\z")]
    private static partial Regex IdShape();

    // Fixed titles only: no run id, no echo of caller input and no exception text, so two different
    // not-found causes produce byte-identical bodies (invariant 11).
    private static IResult Problem(int status, string title) =>
        Results.Problem(statusCode: status, title: title, detail: null, type: null);

    private static bool TryReadIdentity(HttpRequest http, out string tenantId, out string userId, out Role role)
    {
        tenantId = http.Headers["X-Tenant-Id"].ToString();
        userId = http.Headers["X-User-Id"].ToString();
        role = default;

        return IdShape().IsMatch(tenantId)
            && IdShape().IsMatch(userId)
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
