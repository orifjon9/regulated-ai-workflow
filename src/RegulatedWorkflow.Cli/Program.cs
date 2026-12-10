using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RegulatedWorkflow.Cli;
using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Workflow;

// A named entry class, not top-level statements: the generated `Program` type would clash with the
// API's `Program` in the test project, which references both adapters.
internal static class CliEntry
{
    private static async Task<int> Main(string[] args)
    {
        var parsed = CliArguments.Parse(args);
        if (parsed.Command == CliCommand.Help && parsed.Error is null)
        {
            Console.WriteLine(CliArguments.Usage);
            return 0;
        }
        if (parsed.Error is not null)
        {
            Console.Error.WriteLine(parsed.Error);
            Console.Error.WriteLine(CliArguments.Usage);
            return 2;
        }

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning).AddConsole());
        services.AddRegulatedWorkflowCore();
        await using var provider = services.BuildServiceProvider();
        var orchestrator = provider.GetRequiredService<WorkflowOrchestrator>();

        if (parsed.Command == CliCommand.Demo)
        {
            var demo = new DemoRunner(orchestrator, provider.GetRequiredService<IAuditLog>());
            return await demo.RunAsync(Console.Out, CancellationToken.None) ? 0 : 1;
        }

        var result = await orchestrator.RunWorkflowAsync(parsed.Request!, CancellationToken.None);
        Console.WriteLine(DemoRunner.Render(result));
        return result is WorkflowResult.Failed ? 1 : 0;
    }
}
