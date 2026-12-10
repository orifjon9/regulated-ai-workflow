using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Actions;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;
using RegulatedWorkflow.Core.Stores;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRegulatedWorkflowCore(this IServiceCollection services)
    {
        // Singletons on purpose: scoped/transient would silently reset vendor status (and later audit
        // and idempotency state) on every request (invariant 10).
        services.AddSingleton<IDirectoryStore>(_ => new InMemoryDirectoryStore(SeedData.Users));
        services.AddSingleton<IVendorStore>(_ => new InMemoryVendorStore(SeedData.Vendors));
        services.AddSingleton<IEvidenceStore>(_ => new InMemoryEvidenceStore(SeedData.Documents));
        services.AddSingleton<InjectionDetector>();
        services.AddSingleton<EvidenceService>();
        services.AddSingleton<IRiskModel, MockRiskModel>();
        services.AddSingleton<RiskPromptBuilder>();
        services.AddSingleton<RiskOutputParser>();
        services.AddSingleton<RiskRules>();
        services.AddSingleton<RiskEvaluator>();
        services.AddSingleton(sp => new ActionRegistry(
        [
            new ActionDefinition(
                "markVendorApproved",
                RiskLevel.Medium,
                new HashSet<Role> { Role.Analyst, Role.Approver },
                new MarkVendorApprovedHandler(sp.GetRequiredService<IVendorStore>())),
        ]));
        // Tests and adapters may register their own TimeProvider first (e.g. FakeTimeProvider).
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IAuditLog, InMemoryAuditLog>();
        services.AddSingleton<AuditReader>();
        services.AddSingleton<ApprovalGate>();
        services.AddSingleton<ActionExecutor>();
        services.AddSingleton<WorkflowResponseValidator>();
        services.AddSingleton<WorkflowOrchestrator>();
        return services;
    }
}
