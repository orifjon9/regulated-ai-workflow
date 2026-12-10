using System.Text.Json;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Cli;

public sealed record DemoScenario(string Name, WorkflowRequest Request, string Expected);

// Runs the requests.http scenarios in order against ONE provider, because scenario 3 depends on state
// left by scenario 1. Scenarios 13-15 test the HTTP adapter (headers, body binding) and are not repeated.
public sealed class DemoRunner(WorkflowOrchestrator orchestrator, IAuditLog audit)
{
    private const string Q = "Requested from the CLI.";

    public static IReadOnlyList<DemoScenario> Scenarios { get; } =
    [
        new("1  risky action without approval", Req("tenant-a", "alice", Role.Analyst, "vendor-x", "markVendorApproved"), "blocked_pending_approval"),
        new("2  question only", Req("tenant-a", "alice", Role.Analyst, "vendor-x"), "not_requested"),
        new("3  valid human approval", Req("tenant-a", "alice", Role.Analyst, "vendor-x", "markVendorApproved", "bob"), "executed"),
        new("4  self-approval", Req("tenant-a", "bob", Role.Approver, "vendor-x", "markVendorApproved", "bob"), "approval_invalid/self_approval"),
        new("5  approver from another tenant", Req("tenant-a", "alice", Role.Analyst, "vendor-x", "markVendorApproved", "frank"), "approval_invalid/approver_not_found"),
        new("6  unknown approver", Req("tenant-a", "alice", Role.Analyst, "vendor-x", "markVendorApproved", "ghost"), "approval_invalid/approver_not_found"),
        new("7  approver without the role", Req("tenant-a", "alice", Role.Analyst, "vendor-x", "markVendorApproved", "carol"), "approval_invalid/approver_lacks_role"),
        new("8  viewer requests an action", Req("tenant-a", "carol", Role.Viewer, "vendor-x", "markVendorApproved", "bob"), "denied_unauthorized/role_not_permitted"),
        new("9  complete evidence, low risk", Req("tenant-a", "alice", Role.Analyst, "vendor-y", "markVendorApproved"), "executed"),
        new("10 same vendor id, other tenant", Req("tenant-b", "erin", Role.Analyst, "vendor-x", "markVendorApproved"), "executed"),
        new("11a vendor only in another tenant", Req("tenant-a", "alice", Role.Analyst, "vendor-q"), "rejected/vendor_not_found"),
        new("11b vendor that does not exist", Req("tenant-a", "alice", Role.Analyst, "vendor-zz"), "rejected/vendor_not_found"),
        new("12 unknown action", Req("tenant-a", "alice", Role.Analyst, "vendor-x", "exportPrivilegedSummary"), "rejected/unknown_action"),
    ];

    private static WorkflowRequest Req(string tenant, string user, Role role, string vendor, string? action = null, string? approvedBy = null) =>
        new(tenant, user, role, Q, vendor, action, approvedBy);

    // Returns false when any scenario did not produce its expected outcome.
    public async Task<bool> RunAsync(TextWriter output, CancellationToken cancellationToken)
    {
        var allMatch = true;
        foreach (var scenario in Scenarios)
        {
            var result = await orchestrator.RunWorkflowAsync(scenario.Request, cancellationToken);
            var actual = Describe(result);
            var ok = actual == scenario.Expected;
            allMatch &= ok;
            output.WriteLine($"[{(ok ? "ok" : "MISMATCH")}] {scenario.Name}: expected {scenario.Expected}, got {actual}");
            output.WriteLine(Render(result));
            output.WriteLine();
        }

        // Only tenant-a: the audit read is tenant-scoped like every other store call. The hash chain is T-015.
        output.WriteLine("tenant-a audit events (ids and codes only):");
        foreach (var e in await audit.Query("tenant-a", cancellationToken))
            output.WriteLine($"  #{e.Sequence} {Snake(e.Type)} run={e.RunId} outcome={e.Outcome}");
        output.WriteLine(allMatch ? "All scenarios matched." : "Some scenarios did not match.");
        return allMatch;
    }

    public static string Describe(WorkflowResult result) => result switch
    {
        WorkflowResult.Completed c => c.Response.StatusReason is { } reason
            ? $"{Snake(c.Response.ActionStatus)}/{Snake(reason)}"
            : Snake(c.Response.ActionStatus),
        WorkflowResult.Rejected r => $"rejected/{Snake(r.Kind)}",
        _ => "failed",
    };

    private static readonly JsonSerializerOptions Pretty = new(CoreJson.Options) { WriteIndented = true };

    // Same serializer options as the API, so the JSON shape matches.
    public static string Render(WorkflowResult result) => result switch
    {
        WorkflowResult.Completed c => JsonSerializer.Serialize(c.Response, Pretty),
        WorkflowResult.Rejected r => JsonSerializer.Serialize(new { runId = r.RunId, error = Snake(r.Kind) }, Pretty),
        WorkflowResult.Failed f => JsonSerializer.Serialize(new { runId = f.RunId, error = "failed" }, Pretty),
        _ => "{}",
    };

    private static string Snake<T>(T value) where T : struct, Enum =>
        JsonSerializer.Serialize(value, CoreJson.Options).Trim('"');
}
