using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RegulatedWorkflow.Cli;
using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Tests;

public class CliTests
{
    private static ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddRegulatedWorkflowCore();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Demo_AllScenariosMatchExpected()
    {
        await using var provider = Build();
        var demo = new DemoRunner(provider.GetRequiredService<WorkflowOrchestrator>(), provider.GetRequiredService<IAuditLog>());
        var output = new StringWriter();

        var allMatch = await demo.RunAsync(output, CancellationToken.None);

        Assert.True(allMatch, output.ToString());
        Assert.Equal(DemoRunner.Scenarios.Count, output.ToString().Split("[ok]").Length - 1);
        Assert.DoesNotContain("MISMATCH", output.ToString());
    }

    [Fact]
    public async Task Demo_OutputHasNoQuestionText()
    {
        await using var provider = Build();
        var demo = new DemoRunner(provider.GetRequiredService<WorkflowOrchestrator>(), provider.GetRequiredService<IAuditLog>());
        var output = new StringWriter();
        await demo.RunAsync(output, CancellationToken.None);

        // The audit section prints ids and codes only.
        var audit = output.ToString().Split("tenant-a audit events")[1];
        Assert.DoesNotContain("Requested from the CLI", audit);
    }

    [Fact]
    public async Task Run_Scenario1_HasApiShape()
    {
        await using var provider = Build();
        var parsed = CliArguments.Parse(["run", "--tenant", "tenant-a", "--user", "alice", "--role", "analyst",
            "--vendor", "vendor-x", "--action", "markVendorApproved"]);
        Assert.Null(parsed.Error);

        var result = await provider.GetRequiredService<WorkflowOrchestrator>().RunWorkflowAsync(parsed.Request!, CancellationToken.None);
        using var json = JsonDocument.Parse(DemoRunner.Render(result));
        var root = json.RootElement;

        Assert.Equal("high", root.GetProperty("riskLevel").GetString());
        Assert.Equal("blocked_pending_approval", root.GetProperty("actionStatus").GetString());
        Assert.True(root.GetProperty("requiresApproval").GetBoolean());
        Assert.Contains("corr-a-vx-001", root.GetProperty("securityFlags").ToString());
        Assert.DoesNotContain("corr-a-vx-001", root.GetProperty("citations").ToString());
    }

    [Theory]
    [InlineData]
    [InlineData("bogus")]
    [InlineData("run", "--user", "alice", "--role", "analyst", "--vendor", "vendor-x")]
    [InlineData("run", "--tenant", "tenant-a", "--user", "alice", "--role", "2", "--vendor", "vendor-x")]
    [InlineData("run", "--tenant", "tenant-a", "--user", "alice", "--role", "wizard", "--vendor", "vendor-x")]
    [InlineData("run", "--tenant", "tenant-a", "--user", "alice", "--role", "analyst", "--vendor")]
    [InlineData("run", "--tenant", "a", "--tenant", "b", "--user", "alice", "--role", "analyst", "--vendor", "v")]
    [InlineData("run", "--tenant", "a", "--user", "u", "--role", "analyst", "--vendor", "v", "--unknown", "x")]
    [InlineData("demo", "extra")]
    public void ParseArgs_BadInput_ReturnsError(params string[] args)
    {
        var parsed = CliArguments.Parse(args);

        Assert.NotNull(parsed.Error);
        Assert.Null(parsed.Request);
    }

    [Fact]
    public void ParseArgs_Help_HasNoError()
    {
        var parsed = CliArguments.Parse(["--help"]);

        Assert.Equal(CliCommand.Help, parsed.Command);
        Assert.Null(parsed.Error);
    }

    [Fact]
    public void ParseArgs_ValidRun_MapsEveryFlag()
    {
        var parsed = CliArguments.Parse(["run", "--tenant", "tenant-a", "--user", "alice", "--role", "ANALYST", "--vendor", "vendor-x",
            "--action", "markVendorApproved", "--approved-by", "bob", "--question", "hi", "--idempotency-key", "k1"]);

        Assert.Null(parsed.Error);
        Assert.Equal(new WorkflowRequest("tenant-a", "alice", Role.Analyst, "hi", "vendor-x", "markVendorApproved", "bob", "k1"), parsed.Request);
    }

    [Fact]
    public void Help_SaysRoleIsNotAuth()
    {
        Assert.Contains("--role is a demo convenience, not an auth model", CliArguments.Usage);
    }
}
