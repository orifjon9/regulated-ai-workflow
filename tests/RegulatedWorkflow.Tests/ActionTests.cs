using Microsoft.Extensions.DependencyInjection;
using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Actions;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Tests;

public sealed class CountingActionHandler : IActionHandler
{
    public int Calls { get; private set; }
    public string? LastVerifiedApprover { get; private set; }

    public Task<ActionResult> HandleAsync(WorkflowRequest request, string? verifiedApprover, CancellationToken cancellationToken)
    {
        Calls++;
        LastVerifiedApprover = verifiedApprover;
        return Task.FromResult(new ActionResult(request.VendorId, VendorStatus.Approved, verifiedApprover));
    }
}

internal static class ActionTestHost
{
    public static ActionDefinition MarkVendorApproved(IActionHandler handler) =>
        new("markVendorApproved", RiskLevel.Medium, new HashSet<Role> { Role.Analyst, Role.Approver }, handler);

    public static WorkflowRequest Request(
        string userId, Role role, string? approvedBy = null, string tenantId = "tenant-a", string vendorId = "vendor-x") =>
        new(tenantId, userId, role, "Can we approve this vendor?", vendorId, "markVendorApproved", approvedBy);
}

public class ApprovalGateTests
{
    private readonly ApprovalGate _gate = new(new InMemoryDirectoryStore(SeedData.Users));
    private readonly ActionDefinition _action = ActionTestHost.MarkVendorApproved(new CountingActionHandler());

    private GateDecision Gate(WorkflowRequest request, RiskLevel risk) =>
        _gate.RequestOrVerifyApproval(request, _action, risk);

    [Fact]
    public void HighRisk_NoApprover_Blocked()
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst), RiskLevel.High);

        Assert.Equal(GateOutcome.BlockedPendingApproval, d.Outcome);
        Assert.True(d.ApprovalRequired);
        Assert.Null(d.VerifiedApprover);
    }

    [Fact]
    public void HighRisk_ValidApprover_Authorized()
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst, "bob"), RiskLevel.High);

        Assert.Equal(GateOutcome.Authorized, d.Outcome);
        Assert.Null(d.Reason);
        Assert.Equal("bob", d.VerifiedApprover);
    }

    [Fact]
    public void SelfApproval_Invalid()
    {
        // bob holds the approver role, so only the self check can reject him (SPEC §7 order).
        var d = Gate(ActionTestHost.Request("bob", Role.Approver, "bob"), RiskLevel.High);

        Assert.Equal(GateOutcome.ApprovalInvalid, d.Outcome);
        Assert.Equal(StatusReason.SelfApproval, d.Reason);
        Assert.Null(d.VerifiedApprover);
    }

    [Fact]
    public void AnalystApprovingSelf_LacksRole()
    {
        // The role check (step 5) comes before the self check (step 6), so alice gets the role reason.
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst, "alice"), RiskLevel.High);

        Assert.Equal(GateOutcome.ApprovalInvalid, d.Outcome);
        Assert.Equal(StatusReason.ApproverLacksRole, d.Reason);
    }

    [Theory]
    [InlineData("frank")] // exists, but in tenant-b
    [InlineData("ghost")] // does not exist anywhere
    public void OtherTenantOrUnknownApprover_SameReason(string approvedBy)
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst, approvedBy), RiskLevel.High);

        Assert.Equal(new GateDecision(GateOutcome.ApprovalInvalid, StatusReason.ApproverNotFound, true, null), d);
    }

    [Fact]
    public void ViewerAsApprover_LacksRole()
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst, "carol"), RiskLevel.High);

        Assert.Equal(GateOutcome.ApprovalInvalid, d.Outcome);
        Assert.Equal(StatusReason.ApproverLacksRole, d.Reason);
    }

    [Fact]
    public void ViewerRequester_DeniedBeforeApproverChecks()
    {
        // bob is a perfectly valid approver, but the requester's role is checked first.
        var d = Gate(ActionTestHost.Request("carol", Role.Viewer, "bob"), RiskLevel.High);

        Assert.Equal(GateOutcome.DeniedUnauthorized, d.Outcome);
        Assert.Equal(StatusReason.RoleNotPermitted, d.Reason);
        Assert.Null(d.VerifiedApprover);
    }

    [Fact]
    public void LowRisk_AnalystNoApprover_AuthorizedWithoutApproval()
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst), RiskLevel.Low);

        Assert.Equal(new GateDecision(GateOutcome.Authorized, null, false, null), d);
    }

    [Fact]
    public void LowRisk_BogusApprovedBy_IsIgnoredNotVerified()
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst, "ghost"), RiskLevel.Low);

        Assert.Equal(GateOutcome.Authorized, d.Outcome);
        Assert.Null(d.VerifiedApprover);
    }

    [Theory]
    [InlineData(RiskLevel.Low, false)]
    [InlineData(RiskLevel.Medium, true)]
    [InlineData(RiskLevel.High, true)]
    public void Threshold_IsInclusive(RiskLevel risk, bool approvalRequired)
    {
        var d = Gate(ActionTestHost.Request("alice", Role.Analyst), risk);

        Assert.Equal(approvalRequired, d.ApprovalRequired);
        Assert.Equal(approvalRequired ? GateOutcome.BlockedPendingApproval : GateOutcome.Authorized, d.Outcome);
    }

    [Theory]
    [InlineData(RiskLevel.Low)]
    [InlineData(RiskLevel.High)]
    public void ViewerRequester_DeniedAtAnyRisk(RiskLevel risk)
    {
        var d = Gate(ActionTestHost.Request("carol", Role.Viewer), risk);

        Assert.Equal(GateOutcome.DeniedUnauthorized, d.Outcome);
    }

    [Fact]
    public void AuditorRequester_Denied() =>
        Assert.Equal(GateOutcome.DeniedUnauthorized,
            Gate(ActionTestHost.Request("dana", Role.Auditor, "bob"), RiskLevel.High).Outcome);

    [Fact]
    public void Approver_LookupIsTenantScoped()
    {
        // erin (tenant-b) asks for frank (tenant-b): fine. The same request made from tenant-a is not.
        var fromB = _gate.RequestOrVerifyApproval(
            ActionTestHost.Request("erin", Role.Analyst, "frank", tenantId: "tenant-b"), _action, RiskLevel.High);
        var fromA = Gate(ActionTestHost.Request("alice", Role.Analyst, "frank"), RiskLevel.High);

        Assert.Equal(GateOutcome.Authorized, fromB.Outcome);
        Assert.Equal(GateOutcome.ApprovalInvalid, fromA.Outcome);
    }
}

public class ActionRegistryTests
{
    private readonly ActionRegistry _registry = new([ActionTestHost.MarkVendorApproved(new CountingActionHandler())]);

    [Fact]
    public void ExactName_IsFound() =>
        Assert.NotNull(_registry.Find("markVendorApproved"));

    [Theory]
    [InlineData("MarkVendorApproved")]
    [InlineData("markvendorapproved")]
    [InlineData("markVendorApproved ")]
    [InlineData("exportPrivilegedSummary")]
    [InlineData("")]
    public void UnknownOrWrongCase_NotFound(string name) =>
        Assert.Null(_registry.Find(name));

    [Fact]
    public void ServiceRegistration_HasOnlyMarkVendorApproved()
    {
        using var provider = new ServiceCollection().AddRegulatedWorkflowCore().BuildServiceProvider();
        var registry = provider.GetRequiredService<ActionRegistry>();

        var action = registry.Find("markVendorApproved")!;

        Assert.Equal(RiskLevel.Medium, action.ApprovalThreshold);
        Assert.Equal(new HashSet<Role> { Role.Analyst, Role.Approver }, action.AllowedRequesterRoles);
        Assert.Null(registry.Find("exportPrivilegedSummary"));
    }
}

public class ActionExecutorTests
{
    [Fact]
    public async Task MarkVendorApproved_ChangesOnlyOwnTenant()
    {
        var vendors = new InMemoryVendorStore(SeedData.Vendors);
        var action = ActionTestHost.MarkVendorApproved(new MarkVendorApprovedHandler(vendors));

        var result = await new ActionExecutor().ExecuteMockAction(
            action, ActionTestHost.Request("alice", Role.Analyst, "bob"), "bob", CancellationToken.None);

        Assert.Equal(new ActionResult("vendor-x", VendorStatus.Approved, "bob"), result);
        Assert.Equal(VendorStatus.Approved, vendors.Find("tenant-a", "vendor-x")!.Status);
        Assert.Equal(VendorStatus.PendingReview, vendors.Find("tenant-a", "vendor-y")!.Status);
        Assert.Equal(VendorStatus.PendingReview, vendors.Find("tenant-b", "vendor-x")!.Status);
    }

    [Fact]
    public async Task VendorOnlyInOtherTenant_ThrowsAndChangesNothing()
    {
        var vendors = new InMemoryVendorStore(SeedData.Vendors);
        var action = ActionTestHost.MarkVendorApproved(new MarkVendorApprovedHandler(vendors));
        var request = ActionTestHost.Request("alice", Role.Analyst, "bob", vendorId: "vendor-q");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new ActionExecutor().ExecuteMockAction(action, request, "bob", CancellationToken.None));

        Assert.Equal(VendorStatus.PendingReview, vendors.Find("tenant-b", "vendor-q")!.Status);
        Assert.All(SeedData.Vendors, v => Assert.Equal(VendorStatus.PendingReview, vendors.Find(v.TenantId, v.VendorId)!.Status));
    }

    [Fact]
    public async Task Executor_CallsHandlerOnceWithVerifiedApproverNotTheClaim()
    {
        var handler = new CountingActionHandler();

        // The request claims "mallory"; only the verified value passed by the caller is used.
        var result = await new ActionExecutor().ExecuteMockAction(
            ActionTestHost.MarkVendorApproved(handler),
            ActionTestHost.Request("alice", Role.Analyst, "mallory"), null, CancellationToken.None);

        Assert.Equal(1, handler.Calls);
        Assert.Null(handler.LastVerifiedApprover);
        Assert.Null(result.ApprovedBy);
    }
}
