using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;
using RegulatedWorkflow.Core.Stores;

namespace RegulatedWorkflow.Tests;

// Simulates a compromised or broken model: returns exactly the text it was given.
public sealed class ScriptedRiskModel(string json) : IRiskModel
{
    public Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken) => Task.FromResult(json);
}

public sealed class ThrowingRiskModel(Exception exception) : IRiskModel
{
    public Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken) => throw exception;
}

public static class RiskTestHost
{
    public static RiskEvaluator Evaluator(IRiskModel model) =>
        new(model, new RiskPromptBuilder(), new RiskOutputParser(), new RiskRules());

    public static SearchEvidenceResult.Found Search(string tenantId, string vendorId, params EvidenceDocument[] extra)
    {
        var service = new EvidenceService(
            new InMemoryVendorStore(SeedData.Vendors),
            new InMemoryEvidenceStore(SeedData.Documents.Concat(extra)),
            new InjectionDetector());
        return Assert.IsType<SearchEvidenceResult.Found>(service.SearchEvidence(tenantId, vendorId));
    }

    public static Task<RiskAssessment> Run(
        string tenantId, string vendorId, IRiskModel? model = null, params EvidenceDocument[] extra)
    {
        var vendor = new InMemoryVendorStore(SeedData.Vendors).Find(tenantId, vendorId)!;
        return Evaluator(model ?? new MockRiskModel())
            .EvaluateRisk(vendor, Search(tenantId, vendorId, extra), CancellationToken.None);
    }

    public static string ModelJson(
        string risk = "low", string summary = "ok", string[]? reasons = null, string[]? cited = null, string extra = "")
    {
        var r = string.Join(",", (reasons ?? ["ok"]).Select(x => $"\"{x}\""));
        var c = string.Join(",", (cited ?? []).Select(x => $"\"{x}\""));
        return $"{{\"riskLevel\":\"{risk}\",\"summary\":\"{summary}\",\"reasons\":[{r}],\"citedDocumentIds\":[{c}]{extra}}}";
    }

    public static EvidenceDocument Doc(string id, string tenant, string? vendor, DocumentKind kind, string text, params string[] tags) =>
        new(id, tenant, vendor, kind, DocumentSource.VendorSupplied, "t", text, new HashSet<string>(tags));
}
