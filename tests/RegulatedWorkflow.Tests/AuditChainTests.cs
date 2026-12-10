using Microsoft.Extensions.Time.Testing;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Tests;

public class AuditChainTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private static InMemoryAuditLog NewLog() => new(new FakeTimeProvider(Start));

    private static async Task<IReadOnlyList<AuditEvent>> ThreeEvents(InMemoryAuditLog log)
    {
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "run-1", reasonCodes: ["missing_evidence"], documentIds: ["policy-a-001"]), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "run-1", AuditEventType.ActionAttempted), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "run-2"), default);
        return await log.Query("tenant-a", default);
    }

    // Every field of the middle event, changed one at a time. Stored events are immutable and the log has no
    // edit method, so tampering is simulated on copies handed to the same verifier the log uses.
    public static TheoryData<string, Func<AuditEvent, AuditEvent>> Edits => new()
    {
        { nameof(AuditEvent.EventId), e => e with { EventId = "forged" } },
        { nameof(AuditEvent.Sequence), e => e with { Sequence = e.Sequence + 10 } },
        { nameof(AuditEvent.Timestamp), e => e with { Timestamp = e.Timestamp.AddSeconds(1) } },
        { nameof(AuditEvent.TenantId), e => e with { TenantId = "tenant-b" } },
        { nameof(AuditEvent.RunId), e => e with { RunId = "other-run" } },
        { nameof(AuditEvent.Type), e => e with { Type = AuditEventType.ActionExecuted } },
        { nameof(AuditEvent.ActorUserId), e => e with { ActorUserId = "mallory" } },
        { nameof(AuditEvent.ActorRole), e => e with { ActorRole = Role.Approver } },
        { nameof(AuditEvent.Action), e => e with { Action = "markVendorApproved" } },
        { nameof(AuditEvent.VendorId), e => e with { VendorId = "vendor-y" } },
        { nameof(AuditEvent.RiskLevel), e => e with { RiskLevel = RiskLevel.Low } },
        { nameof(AuditEvent.Outcome), e => e with { Outcome = "executed" } },
        { nameof(AuditEvent.ReasonCodes), e => e with { ReasonCodes = ["added"] } },
        { nameof(AuditEvent.EvidenceDocumentIds), e => e with { EvidenceDocumentIds = ["soc2-b-vx-001"] } },
        { nameof(AuditEvent.ApprovedBy), e => e with { ApprovedBy = "bob" } },
        { nameof(AuditEvent.IdempotencyKeyHash), e => e with { IdempotencyKeyHash = "abc" } },
        { nameof(AuditEvent.QuestionHash), e => e with { QuestionHash = "abc" } },
        { nameof(AuditEvent.PreviousHash), e => e with { PreviousHash = "abc" } },
        { nameof(AuditEvent.Hash), e => e with { Hash = "abc" } },
    };

    [Fact]
    public async Task UntouchedLog_VerifiesTrue()
    {
        var log = NewLog();
        var events = await ThreeEvents(log);

        Assert.True(await log.VerifyChain("tenant-a", default));
        Assert.True(AuditChain.Verify(events));
        Assert.Equal(AuditChain.Genesis, events[0].PreviousHash);
        Assert.Equal(events[0].Hash, events[1].PreviousHash);
        Assert.Equal(events[1].Hash, events[2].PreviousHash);
    }

    [Fact]
    public async Task EmptyOrUnknownTenant_VerifiesTrue()
    {
        Assert.True(await NewLog().VerifyChain("tenant-a", default));
    }

    [Theory]
    [MemberData(nameof(Edits))]
    public async Task Tampering_BreaksChain(string field, Func<AuditEvent, AuditEvent> edit)
    {
        var events = (await ThreeEvents(NewLog())).ToList();
        Assert.True(AuditChain.Verify(events));

        events[1] = edit(events[1]);

        Assert.False(AuditChain.Verify(events), $"changing {field} must break the chain");
    }

    [Fact]
    public async Task Tampering_FirstAndLastEvent_BreaksChain()
    {
        var events = await ThreeEvents(NewLog());

        Assert.False(AuditChain.Verify([events[0] with { Outcome = "x" }, events[1], events[2]]));
        Assert.False(AuditChain.Verify([events[0], events[1], events[2] with { Outcome = "x" }]));
    }

    [Fact]
    public async Task RemovedOrReorderedEvents_BreakChain()
    {
        var events = await ThreeEvents(NewLog());

        Assert.False(AuditChain.Verify([events[0], events[2]]));
        Assert.False(AuditChain.Verify([events[1], events[2]]));
        Assert.False(AuditChain.Verify([events[0], events[2], events[1]]));
    }

    [Fact]
    public async Task ChainsArePerTenant()
    {
        var log = NewLog();
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);
        var before = await log.Query("tenant-a", default);

        await log.WriteAuditEvent(AuditTestHost.Event("tenant-b"), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-b"), default);

        var a = await log.Query("tenant-a", default);
        var b = await log.Query("tenant-b", default);
        Assert.Equal(before, a);
        Assert.Equal(AuditChain.Genesis, b[0].PreviousHash);
        Assert.NotEqual(a[0].Hash, b[0].Hash);
        Assert.True(await log.VerifyChain("tenant-a", default));
        Assert.True(await log.VerifyChain("tenant-b", default));
    }

    [Fact]
    public async Task ParallelWrites_ChainStaysValid()
    {
        var log = NewLog();

        await Task.WhenAll(Enumerable.Range(0, 100).Select(i =>
            Task.Run(() => log.WriteAuditEvent(AuditTestHost.Event(i % 2 == 0 ? "tenant-a" : "tenant-b", $"run-{i}"), default))));

        Assert.Equal(50, (await log.Query("tenant-a", default)).Count);
        Assert.True(await log.VerifyChain("tenant-a", default));
        Assert.True(await log.VerifyChain("tenant-b", default));
    }

    [Theory]
    [InlineData(Role.Analyst)]
    [InlineData(Role.Approver)]
    [InlineData(Role.Viewer)]
    public async Task Reader_NonAuditor_IsDenied(Role role)
    {
        var log = NewLog();
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);

        Assert.IsType<AuditReadResult.Denied>(await new AuditReader(log).Read("tenant-a", role, default));
    }

    [Fact]
    public async Task Reader_Auditor_GetsOwnTenantOnly()
    {
        var log = NewLog();
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-b"), default);

        var trail = Assert.IsType<AuditReadResult.Trail>(await new AuditReader(log).Read("tenant-a", Role.Auditor, default));

        Assert.True(trail.ChainValid);
        Assert.All(trail.Events, e => Assert.Equal("tenant-a", e.TenantId));
        Assert.Single(trail.Events);
    }
}
