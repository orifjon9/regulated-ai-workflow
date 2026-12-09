using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegulatedWorkflow.Core.Risk;

// The only way model output enters the system (invariant 4). Any problem returns null, and the caller
// treats null as high risk. It never throws for bad model output.
public sealed class RiskOutputParser
{
    private const int MaxInputChars = 20_000;

    // Deliberately not CoreJson.Options: that uses the Web defaults, which are case-insensitive.
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };

    public ModelRiskOutput? Parse(string? raw, IReadOnlySet<string> retrievedDocumentIds)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > MaxInputChars) return null;

        try
        {
            var output = JsonSerializer.Deserialize<ModelRiskOutput>(raw, Options);
            return output is not null && IsValid(output, retrievedDocumentIds) ? output : null;
        }
        catch (Exception)
        {
            // Fail closed on anything at all, including JsonException and unsupported shapes.
            return null;
        }
    }

    private static bool IsValid(ModelRiskOutput o, IReadOnlySet<string> retrieved) =>
        Enum.IsDefined(o.RiskLevel)
        && o.Summary is { Length: <= 500 }
        && o.Reasons is { Count: >= 1 and <= 10 } && o.Reasons.All(r => r is { Length: <= 300 })
        && o.CitedDocumentIds is { Count: <= 20 }
        // Citations must come from this run's tenant-scoped retrieval, so a cross-tenant ID is invalid.
        && o.CitedDocumentIds.All(id => id is not null && retrieved.Contains(id));
}
