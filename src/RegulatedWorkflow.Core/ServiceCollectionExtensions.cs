using Microsoft.Extensions.DependencyInjection;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;
using RegulatedWorkflow.Core.Stores;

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
        return services;
    }
}
