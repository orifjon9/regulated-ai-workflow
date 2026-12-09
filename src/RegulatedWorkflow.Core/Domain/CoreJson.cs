using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegulatedWorkflow.Core.Domain;

public static class CoreJson
{
    // allowIntegerValues: false so a numeric enum value can never select a different member.
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };
}
