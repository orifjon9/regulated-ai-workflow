using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Stores;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Tests;

// One app per test: the stores are singletons, so a fresh host keeps vendor status and audit events isolated.
internal sealed class ApiHost : IDisposable
{
    private readonly WebApplicationFactory<Program> _baseFactory = new();
    private readonly WebApplicationFactory<Program> _factory;

    public HttpClient Client { get; }

    public ApiHost(Action<IServiceCollection>? configure = null)
    {
        _factory = _baseFactory.WithWebHostBuilder(b =>
        {
            if (configure is not null) b.ConfigureServices(configure);
        });
        Client = _factory.CreateClient();
    }

    public T Get<T>() where T : notnull => _factory.Services.GetRequiredService<T>();

    public async Task<IReadOnlyList<AuditEvent>> Events(string tenantId) =>
        await Get<IAuditLog>().Query(tenantId, default);

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
        _baseFactory.Dispose();
    }
}

public class ApiTests
{
    private const string Question = "Can we approve Vendor X?";

    private static string Body(string vendorId = "vendor-x", string? action = "markVendorApproved", string? approvedBy = null, string question = Question) =>
        JsonSerializer.Serialize(new { question, vendorId, requestedAction = action, approvedBy });

    private static Task<HttpResponseMessage> Run(
        ApiHost host, string json, string? tenant = "tenant-a", string? user = "alice", string? role = "analyst", string? idempotencyKey = null)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/workflows/run")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        if (tenant is not null) message.Headers.Add("X-Tenant-Id", tenant);
        if (user is not null) message.Headers.Add("X-User-Id", user);
        if (role is not null) message.Headers.Add("X-User-Role", role);
        if (idempotencyKey is not null) message.Headers.Add("Idempotency-Key", idempotencyKey);
        return host.Client.SendAsync(message);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private static void AssertProblem(HttpResponseMessage response, HttpStatusCode status) =>
        Assert.Equal(("application/problem+json", status), (response.Content.Headers.ContentType?.MediaType, response.StatusCode));

    [Theory]
    [InlineData(null, "alice", "analyst")]
    [InlineData("tenant-a", null, "analyst")]
    [InlineData("tenant-a", "alice", null)]
    [InlineData("", "alice", "analyst")]
    [InlineData("tenant-a", "alice", "root")]
    [InlineData("tenant-a", "alice", "1")]
    public async Task MissingIdentity_401(string? tenant, string? user, string? role)
    {
        using var host = new ApiHost();

        var response = await Run(host, Body(), tenant, user, role);

        AssertProblem(response, HttpStatusCode.Unauthorized);
        Assert.Empty(await host.Events("tenant-a"));
        Assert.Equal(VendorStatus.PendingReview, host.Get<IVendorStore>().Find("tenant-a", "vendor-x")!.Status);
    }

    [Theory]
    [InlineData("tenant a")]                  // space
    [InlineData("tenant/a")]
    [InlineData("tenant-aé")]            // non-ASCII
    public async Task BadlyShapedIds_401AndNothingAudited(string badId)
    {
        using var host = new ApiHost();

        // Header values must stay valid for the HTTP client, so the odd characters go in as ASCII-safe variants.
        var tenant = Run(host, Body(), tenant: Uri.EscapeDataString(badId));
        var user = Run(host, Body(), user: Uri.EscapeDataString(badId));

        AssertProblem(await tenant, HttpStatusCode.Unauthorized);
        AssertProblem(await user, HttpStatusCode.Unauthorized);
        Assert.Empty(await host.Events("tenant-a"));
    }

    [Fact]
    public async Task OversizedIds_401AndNothingAudited()
    {
        using var host = new ApiHost();
        var tooLong = new string('t', 65);

        AssertProblem(await Run(host, Body(), tenant: tooLong), HttpStatusCode.Unauthorized);
        AssertProblem(await Run(host, Body(), user: tooLong), HttpStatusCode.Unauthorized);
        Assert.Empty(await host.Events(tooLong));
        Assert.Empty(await host.Events("tenant-a"));
    }

    [Fact]
    public async Task IdAtMaxLength_IsAccepted()
    {
        using var host = new ApiHost();

        // 64 characters passes the shape check; the tenant is unknown, so the vendor lookup answers 404, not 401.
        AssertProblem(await Run(host, Body(), tenant: new string('t', 64)), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("""{"question":"","vendorId":"vendor-x"}""")]
    public async Task NoIdentityAndInvalidBody_401NotValidationError(string json)
    {
        using var host = new ApiHost();

        var response = await Run(host, json, tenant: null, user: null, role: null);

        AssertProblem(response, HttpStatusCode.Unauthorized);
        Assert.DoesNotContain("question", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/API/workflows/run")]
    [InlineData("/api/workflows/run/")]
    [InlineData("/Api/Workflows/Run")]
    public async Task NoIdentityAndInvalidBody_OnCaseVariantOrTrailingSlashPath_401(string path)
    {
        using var host = new ApiHost();
        var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new StringContent("""{"question":"","vendorId":"vendor-x"}""", Encoding.UTF8, "application/json"),
        };

        var response = await host.Client.SendAsync(message);

        AssertProblem(response, HttpStatusCode.Unauthorized);
        Assert.Empty(await host.Events("tenant-a"));
    }

    [Fact]
    public async Task Scenario1_ShapeMatchesSpec()
    {
        using var host = new ApiHost();

        var response = await Run(host, Body());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await Json(response);
        Assert.Equal(
            ["actionStatus", "auditEventIds", "citations", "idempotentReplay", "missingEvidence", "reasons", "recommendation",
             "requiresApproval", "riskLevel", "runId", "securityFlags", "statusReason", "vendorId"],
            json.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal("blocked_pending_approval", json.GetProperty("actionStatus").GetString());
        Assert.Equal("high", json.GetProperty("riskLevel").GetString());
        Assert.Equal("Do not approve yet.", json.GetProperty("recommendation").GetString());
        Assert.Equal("vendor-x", json.GetProperty("vendorId").GetString());
        Assert.True(json.GetProperty("requiresApproval").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("statusReason").ValueKind);
        Assert.False(json.GetProperty("idempotentReplay").GetBoolean());
        Assert.Equal(["SOC 2 report", "data retention schedule", "breach notification clause"],
            json.GetProperty("missingEvidence").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(2, json.GetProperty("auditEventIds").GetArrayLength());
        Assert.All(json.GetProperty("citations").EnumerateArray(), c =>
            Assert.Equal(["documentId", "snippet"], c.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)));
        var flag = Assert.Single(json.GetProperty("securityFlags").EnumerateArray());
        Assert.Equal(["documentId", "flag"], flag.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal("corr-a-vx-001", flag.GetProperty("documentId").GetString());
        Assert.DoesNotContain(json.GetProperty("citations").EnumerateArray(), c => c.GetProperty("documentId").GetString() == "corr-a-vx-001");
        Assert.Equal(VendorStatus.PendingReview, host.Get<IVendorStore>().Find("tenant-a", "vendor-x")!.Status);
    }

    [Fact]
    public async Task QuestionOnly_NotRequested()
    {
        using var host = new ApiHost();

        var json = await Json(await Run(host, Body(action: null)));

        Assert.Equal("not_requested", json.GetProperty("actionStatus").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("requiresApproval").ValueKind);
    }

    [Fact]
    public async Task ValidApprover_Executes()
    {
        using var host = new ApiHost();

        var response = await Run(host, Body(approvedBy: "bob"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("executed", (await Json(response)).GetProperty("actionStatus").GetString());
        Assert.Equal(VendorStatus.Approved, host.Get<IVendorStore>().Find("tenant-a", "vendor-x")!.Status);
    }

    [Fact]
    public async Task ViewerIsDenied_WithStatus200()
    {
        using var host = new ApiHost();

        var response = await Run(host, Body(approvedBy: "bob"), user: "carol", role: "viewer");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await Json(response);
        Assert.Equal("denied_unauthorized", json.GetProperty("actionStatus").GetString());
        Assert.Equal("role_not_permitted", json.GetProperty("statusReason").GetString());
        Assert.Equal(VendorStatus.PendingReview, host.Get<IVendorStore>().Find("tenant-a", "vendor-x")!.Status);
    }

    [Fact]
    public async Task RoleHeader_IsMatchedByNameIgnoringCase()
    {
        using var host = new ApiHost();

        Assert.Equal(HttpStatusCode.OK, (await Run(host, Body(), role: "Analyst")).StatusCode);
    }

    [Theory]
    [InlineData("""{"vendorId":"vendor-x"}""")]                                        // missing question
    [InlineData("""{"question":"hi"}""")]                                              // missing vendorId
    [InlineData("""{"question":"","vendorId":"vendor-x"}""")]                          // empty question
    [InlineData("""{"question":"hi","vendorId":"Vendor X"}""")]                        // bad vendorId
    [InlineData("""{"question":"hi","vendorId":"vendor-x","tenantId":"tenant-b"}""")]  // body tries to pick the tenant
    [InlineData("""{"question":"hi","vendorId":"vendor-x","role":"approver"}""")]      // body tries to pick the role
    [InlineData("{ not json")]
    [InlineData("")]
    public async Task InvalidInput_400(string json)
    {
        using var host = new ApiHost();

        var response = await Run(host, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", text);
        Assert.DoesNotContain("   at ", text);
        Assert.Equal(VendorStatus.PendingReview, host.Get<IVendorStore>().Find("tenant-a", "vendor-x")!.Status);
    }

    [Fact]
    public async Task OverLongQuestion_400()
    {
        using var host = new ApiHost();

        var response = await Run(host, Body(question: new string('q', 1001)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownAction_400AndAudited()
    {
        using var host = new ApiHost();

        var response = await Run(host, Body(action: "exportPrivilegedSummary"));

        AssertProblem(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain("exportPrivilegedSummary", await response.Content.ReadAsStringAsync());
        var events = await host.Events("tenant-a");
        Assert.Equal([AuditEventType.WorkflowEvaluated, AuditEventType.ActionAttempted], events.Select(e => e.Type));
        Assert.Equal("unknown_action", events[1].Outcome);
    }

    [Fact]
    public async Task CrossTenantVendor_SameAsUnknown404()
    {
        using var host = new ApiHost();

        var cross = await Run(host, Body("vendor-q"));
        var unknown = await Run(host, Body("vendor-zz"));

        AssertProblem(cross, HttpStatusCode.NotFound);
        AssertProblem(unknown, HttpStatusCode.NotFound);
        var crossBody = await cross.Content.ReadAsStringAsync();
        Assert.Equal(crossBody, await unknown.Content.ReadAsStringAsync());
        Assert.DoesNotContain("vendor-q", crossBody);
    }

    [Fact]
    public async Task IdempotencyKeyHeader_IsPassedToCore()
    {
        using var host = new ApiHost();

        Assert.Equal(HttpStatusCode.OK, (await Run(host, Body(), idempotencyKey: "key-1")).StatusCode);
        // A key longer than 128 characters is rejected by Core's validation, which proves it arrived there.
        Assert.Equal(HttpStatusCode.BadRequest, (await Run(host, Body(), idempotencyKey: new string('k', 129))).StatusCode);
    }

    private static Task<HttpResponseMessage> GetAudit(ApiHost host, string? tenant, string? user, string? role)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/audit");
        if (tenant is not null) message.Headers.Add("X-Tenant-Id", tenant);
        if (user is not null) message.Headers.Add("X-User-Id", user);
        if (role is not null) message.Headers.Add("X-User-Role", role);
        return host.Client.SendAsync(message);
    }

    [Fact]
    public async Task Audit_AuditorOnly_TenantScoped()
    {
        using var host = new ApiHost();
        await Run(host, Body(approvedBy: "bob"));
        await Run(host, Body(), tenant: "tenant-b", user: "erin");

        var denied = await GetAudit(host, "tenant-a", "alice", "analyst");
        var allowed = await GetAudit(host, "tenant-a", "dana", "auditor");

        AssertProblem(denied, HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        var json = await Json(allowed);
        Assert.True(json.GetProperty("chainValid").GetBoolean());
        var events = json.GetProperty("events").EnumerateArray().ToList();
        Assert.Equal(3, events.Count);
        Assert.All(events, e => Assert.Equal("tenant-a", e.GetProperty("tenantId").GetString()));
        Assert.Equal((await host.Events("tenant-a")).Select(e => e.EventId),
            events.Select(e => e.GetProperty("eventId").GetString()));
    }

    [Theory]
    [InlineData(null, "dana", "auditor")]
    [InlineData("tenant-a", null, "auditor")]
    [InlineData("tenant-a", "dana", null)]
    [InlineData("tenant-a", "dana", "root")]
    public async Task Audit_MissingOrBadIdentity_401(string? tenant, string? user, string? role)
    {
        using var host = new ApiHost();

        AssertProblem(await GetAudit(host, tenant, user, role), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Health_200()
    {
        using var host = new ApiHost();

        var response = await host.Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task OtherRoutes_DoNotExist()
    {
        using var host = new ApiHost();

        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.GetAsync("/api/unknown")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await host.Client.GetAsync("/api/workflows/run")).StatusCode);
    }

    [Fact]
    public async Task CoreFailure_500_HasNoInternals()
    {
        using var host = new ApiHost(s => s.AddSingleton<IAuditLog, ThrowingAuditLog>());

        var response = await Run(host, Body(approvedBy: "bob"));

        AssertProblem(response, HttpStatusCode.InternalServerError);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("audit store unavailable", text);
        Assert.DoesNotContain("InvalidOperationException", text);
        Assert.DoesNotContain("   at ", text);
        Assert.Equal(VendorStatus.PendingReview, host.Get<IVendorStore>().Find("tenant-a", "vendor-x")!.Status);
    }

    [Fact]
    public async Task UnhandledException_500_HasNoInternals()
    {
        // Resolving the orchestrator throws inside the request pipeline, which exercises the exception handler.
        using var host = new ApiHost(s => s.AddSingleton<WorkflowOrchestrator>(
            _ => throw new InvalidOperationException("secret-internal-detail")));

        var response = await Run(host, Body());

        AssertProblem(response, HttpStatusCode.InternalServerError);
        var text = await response.Content.ReadAsStringAsync() + response.Headers + response.Content.Headers;
        Assert.DoesNotContain("secret-internal-detail", text);
        Assert.DoesNotContain("InvalidOperationException", text);
        Assert.DoesNotContain("   at ", text);
    }
}
