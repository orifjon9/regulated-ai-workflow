using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Tests;

// Simulates an audit store that is down: callers must treat a throw as "do not execute".
public sealed class ThrowingAuditLog : IAuditLog
{
    public Task<AuditEvent> WriteAuditEvent(NewAuditEvent auditEvent, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("audit store unavailable");

    public Task<IReadOnlyList<AuditEvent>> Query(string tenantId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AuditEvent>>([]);

    public Task<bool> VerifyChain(string tenantId, CancellationToken cancellationToken) => Task.FromResult(true);
}

internal static class AuditTestHost
{
    public static NewAuditEvent Event(
        string tenantId, string runId = "run-1", AuditEventType type = AuditEventType.WorkflowEvaluated,
        IReadOnlyList<string>? reasonCodes = null, IReadOnlyList<string>? documentIds = null) =>
        new(tenantId, runId, type, "alice", Role.Analyst, null, "vendor-x", RiskLevel.High, "evaluated",
            reasonCodes ?? [], documentIds ?? [], null, null, null);
}

public class AuditLogTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private static InMemoryAuditLog NewLog(TimeProvider? time = null) => new(time ?? new FakeTimeProvider(Start));

    [Fact]
    public async Task ParallelWrites_SequenceIsUniqueAndGapFreePerTenant()
    {
        var log = NewLog();

        await Task.WhenAll(Enumerable.Range(0, 200).Select(i =>
            Task.Run(() => log.WriteAuditEvent(AuditTestHost.Event(i % 2 == 0 ? "tenant-a" : "tenant-b", $"run-{i}"), default))));

        foreach (var tenant in new[] { "tenant-a", "tenant-b" })
        {
            var events = await log.Query(tenant, default);
            Assert.Equal(100, events.Count);
            Assert.Equal(Enumerable.Range(1, 100).Select(i => (long)i), events.Select(e => e.Sequence).Order());
        }
    }

    [Fact]
    public async Task Query_IsTenantScoped()
    {
        var log = NewLog();
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "a1"), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-b", "b1"), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "a2"), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-b", "b2"), default);
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "a3"), default);

        var a = await log.Query("tenant-a", default);
        var b = await log.Query("tenant-b", default);

        Assert.Equal(["a1", "a2", "a3"], a.Select(e => e.RunId));
        Assert.Equal([1L, 2L, 3L], a.Select(e => e.Sequence));
        Assert.All(a, e => Assert.Equal("tenant-a", e.TenantId));
        Assert.Equal(["b1", "b2"], b.Select(e => e.RunId));
        Assert.Equal([1L, 2L], b.Select(e => e.Sequence));
        Assert.Empty(await log.Query("tenant-z", default));
    }

    [Fact]
    public async Task UsesTimeProvider()
    {
        var clock = new FakeTimeProvider(Start);
        var log = NewLog(clock);

        var first = await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);
        clock.Advance(TimeSpan.FromMinutes(5));
        var second = await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);

        Assert.Equal(Start, first.Timestamp);
        Assert.Equal(Start.AddMinutes(5), second.Timestamp);
    }

    [Fact]
    public async Task ParallelWrites_UniqueSequence()
    {
        var log = NewLog();

        var writes = Enumerable.Range(0, 100).Select(i => Task.Run(() => log.WriteAuditEvent(AuditTestHost.Event("tenant-a", $"a{i}"), default)))
            .Concat(Enumerable.Range(0, 50).Select(i => Task.Run(() => log.WriteAuditEvent(AuditTestHost.Event("tenant-b", $"b{i}"), default))));
        await Task.WhenAll(writes);

        var a = await log.Query("tenant-a", default);
        var b = await log.Query("tenant-b", default);

        Assert.Equal(100, a.Count);
        Assert.Equal(Enumerable.Range(1, 100).Select(i => (long)i), a.Select(e => e.Sequence));
        Assert.Equal(100, a.Select(e => e.EventId).Distinct().Count());
        Assert.Equal(100, a.Select(e => e.RunId).Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 50).Select(i => (long)i), b.Select(e => e.Sequence));
        Assert.Empty(a.Select(e => e.EventId).Intersect(b.Select(e => e.EventId)));
    }

    [Fact]
    public async Task StoredEvent_CannotBeChangedThroughCallerLists()
    {
        var log = NewLog();
        var reasons = new List<string> { "role_not_permitted" };
        var docs = new List<string> { "policy-a-001" };

        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", reasonCodes: reasons, documentIds: docs), default);
        reasons.Add("tampered");
        docs.Clear();

        var stored = Assert.Single(await log.Query("tenant-a", default));
        Assert.Equal(["role_not_permitted"], stored.ReasonCodes);
        Assert.Equal(["policy-a-001"], stored.EvidenceDocumentIds);
    }

    [Fact]
    public async Task Query_ReturnsSnapshot_LaterWritesDoNotChangeIt()
    {
        var log = NewLog();
        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);
        var snapshot = await log.Query("tenant-a", default);

        await log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), default);

        Assert.Single(snapshot);
    }

    [Fact]
    public async Task WriteAuditEvent_ReturnsStoredEventWithAssignedIds()
    {
        var log = NewLog();

        var stored = await log.WriteAuditEvent(AuditTestHost.Event("tenant-a", "run-9"), default);

        Assert.Equal(1, stored.Sequence);
        Assert.Equal(32, stored.EventId.Length);
        Assert.Equal("run-9", stored.RunId);
        Assert.Equal(stored, Assert.Single(await log.Query("tenant-a", default)));
    }

    [Fact]
    public async Task NoUpdateOrDelete_ByConstruction()
    {
        // VerifyChain only reads. Still nothing that updates or deletes an event.
        string[] expected = ["Query", "VerifyChain", "WriteAuditEvent"];
        string[] Methods(Type t, BindingFlags extra) =>
            t.GetMethods(BindingFlags.Public | BindingFlags.Instance | extra).Select(m => m.Name).Order().ToArray();

        Assert.Equal(expected, Methods(typeof(IAuditLog), BindingFlags.DeclaredOnly));
        Assert.Equal(expected, Methods(typeof(InMemoryAuditLog), BindingFlags.DeclaredOnly));
        Assert.Empty(typeof(InMemoryAuditLog).GetProperties(BindingFlags.Public | BindingFlags.Instance));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task CancelledToken_WritesNothing()
    {
        var log = NewLog();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            log.WriteAuditEvent(AuditTestHost.Event("tenant-a"), cts.Token));

        Assert.Empty(await log.Query("tenant-a", default));
    }

    [Fact]
    public void Registration_IsSingleton()
    {
        using var provider = new ServiceCollection().AddRegulatedWorkflowCore().BuildServiceProvider();

        Assert.Same(provider.GetRequiredService<IAuditLog>(), provider.GetRequiredService<IAuditLog>());
        Assert.IsType<InMemoryAuditLog>(provider.GetRequiredService<IAuditLog>());
    }
}

public class AuditEventTests
{
    // Exact list on purpose: adding any field (for example Question or Snippet) fails this test, which
    // forces a conscious decision that it holds only IDs, codes or hashes (invariant 8).
    private static readonly string[] NewEventFields =
    [
        "TenantId", "RunId", "Type", "ActorUserId", "ActorRole", "Action", "VendorId", "RiskLevel", "Outcome",
        "ReasonCodes", "EvidenceDocumentIds", "ApprovedBy", "IdempotencyKeyHash", "QuestionHash",
    ];

    private static string[] Fields(Type t) =>
        t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name != "EqualityContract").Select(p => p.Name).ToArray();

    [Fact]
    public void Shape_HasNoTextFields()
    {
        Assert.Equal(NewEventFields.Order(), Fields(typeof(NewAuditEvent)).Order());
        // Assigned by the log, never by the caller. The two hashes are digests, not text.
        string[] stamped = ["EventId", "Sequence", "Timestamp", "PreviousHash", "Hash"];
        Assert.Equal(stamped.Concat(NewEventFields).Order(), Fields(typeof(AuditEvent)).Order());
    }

    [Fact]
    public void FieldTypes_AreEnumsIdsAndLists()
    {
        var allowed = new HashSet<Type>
        {
            typeof(string), typeof(long), typeof(DateTimeOffset), typeof(AuditEventType), typeof(Role),
            typeof(RiskLevel), typeof(RiskLevel?), typeof(IReadOnlyList<string>),
        };

        Assert.All(typeof(AuditEvent).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.Name != "EqualityContract"),
            p => Assert.Contains(p.PropertyType, allowed));
    }
}

public class AuditHashesTests
{
    [Fact]
    public void QuestionHash_IsSha256Hex()
    {
        // Known SHA-256 test vector for "abc".
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", AuditHashes.QuestionHash("abc"));
    }

    [Fact]
    public void Hashes_DoNotContainTheInput_AndDiffer()
    {
        const string question = "Can we approve Vendor X for payment data?";

        var hash = AuditHashes.QuestionHash(question);

        Assert.Equal(64, hash.Length);
        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.DoesNotContain("Vendor", hash);
        Assert.NotEqual(hash, AuditHashes.QuestionHash(question + "?"));
        Assert.Equal(hash, AuditHashes.QuestionHash(question));
    }

    [Fact]
    public void IdempotencyKeyHash_IsSha256Hex()
    {
        var hash = AuditHashes.IdempotencyKeyHash("key-123");

        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.DoesNotContain("key-123", hash);
    }
}
