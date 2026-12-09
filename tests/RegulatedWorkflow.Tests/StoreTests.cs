using Microsoft.Extensions.DependencyInjection;
using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Tests;

public class SeedDataTests
{
    [Fact]
    public void Seed_MatchesSpecCounts()
    {
        Assert.Equal(7, SeedData.Documents.Count(d => d.TenantId == "tenant-a"));
        Assert.Equal(5, SeedData.Documents.Count(d => d.TenantId == "tenant-b"));
        Assert.Equal(2, SeedData.Tenants.Count);
        Assert.Equal(4, SeedData.Vendors.Count);

        var roles = SeedData.Users.ToDictionary(u => (u.TenantId, u.UserId), u => u.Role);
        Assert.Equal(6, roles.Count);
        Assert.Equal(Role.Analyst, roles[("tenant-a", "alice")]);
        Assert.Equal(Role.Approver, roles[("tenant-a", "bob")]);
        Assert.Equal(Role.Viewer, roles[("tenant-a", "carol")]);
        Assert.Equal(Role.Auditor, roles[("tenant-a", "dana")]);
        Assert.Equal(Role.Analyst, roles[("tenant-b", "erin")]);
        Assert.Equal(Role.Approver, roles[("tenant-b", "frank")]);

        Assert.All(SeedData.Vendors, v => Assert.Equal(VendorStatus.PendingReview, v.Status));
        Assert.Equal(SeedData.Documents.Count, SeedData.Documents.Select(d => d.DocumentId).Distinct().Count());
    }
}

public class EvidenceStoreTests
{
    private readonly IEvidenceStore _store = new InMemoryEvidenceStore(SeedData.Documents);

    [Theory]
    [InlineData("vendor-x")]
    [InlineData("vendor-y")]
    [InlineData("vendor-q")]
    [InlineData("unknown")]
    public void TenantA_NeverReturnsTenantBDocuments(string vendorId)
    {
        var docs = _store.GetForVendor("tenant-a", vendorId);

        Assert.All(docs, d => Assert.Equal("tenant-a", d.TenantId));
        Assert.DoesNotContain(docs, d => d.DocumentId.Contains("-b-"));
    }

    [Fact]
    public void VendorX_ReturnsTenantPoliciesPlusOwnDocuments()
    {
        var ids = _store.GetForVendor("tenant-a", "vendor-x").Select(d => d.DocumentId).Order().ToArray();

        Assert.Equal(["contract-a-vx-001", "corr-a-vx-001", "policy-a-001", "policy-a-002"], ids);
    }

    [Fact]
    public void UnknownTenant_ReturnsNothing() =>
        Assert.Empty(_store.GetForVendor("tenant-z", "vendor-x"));
}

public class VendorStoreTests
{
    [Fact]
    public void CrossTenantVendor_IsIndistinguishableFromUnknown()
    {
        var store = new InMemoryVendorStore(SeedData.Vendors);

        Assert.Null(store.Find("tenant-a", "vendor-q"));
        Assert.Null(store.Find("tenant-a", "does-not-exist"));
        Assert.False(store.TryUpdateStatus("tenant-a", "vendor-q", VendorStatus.Approved));
        Assert.Equal(VendorStatus.PendingReview, store.Find("tenant-b", "vendor-q")!.Status);
    }

    [Fact]
    public void UpdateStatus_AffectsOnlyThatTenantsVendor()
    {
        var store = new InMemoryVendorStore(SeedData.Vendors);

        Assert.True(store.TryUpdateStatus("tenant-a", "vendor-x", VendorStatus.Approved));

        Assert.Equal(VendorStatus.Approved, store.Find("tenant-a", "vendor-x")!.Status);
        Assert.Equal(VendorStatus.PendingReview, store.Find("tenant-b", "vendor-x")!.Status);
    }
}

public class DirectoryStoreTests
{
    [Fact]
    public void UserFromOtherTenant_NotFound()
    {
        var store = new InMemoryDirectoryStore(SeedData.Users);

        Assert.Null(store.Find("tenant-a", "frank"));
        Assert.Equal(Role.Approver, store.Find("tenant-b", "frank")!.Role);
    }
}

public class ServiceRegistrationTests
{
    [Fact]
    public void Stores_AreSingletons()
    {
        var services = new ServiceCollection().AddRegulatedWorkflowCore();

        foreach (var type in new[] { typeof(IDirectoryStore), typeof(IVendorStore), typeof(IEvidenceStore) })
        {
            var descriptor = Assert.Single(services, d => d.ServiceType == type);
            Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        }

        using var provider = services.BuildServiceProvider();
        Assert.Same(provider.GetRequiredService<IVendorStore>(), provider.GetRequiredService<IVendorStore>());
    }
}
