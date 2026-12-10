using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RegulatedWorkflow.Core.Audit;

// Tamper evidence: every event commits to the one before it, per tenant. Changing, removing or reordering
// an earlier event breaks every later hash. It cannot detect removal of the newest events (nothing after
// them disagrees); production would anchor the head hash outside the store.
public static class AuditChain
{
    public const string Genesis = "";

    public static string Compute(string previousHash, AuditEvent e) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(previousHash + Canonical(e))));

    // The event as JSON without its own Hash. Removing the member from the serialized node (instead of
    // listing fields by hand) means a field added to AuditEvent later is covered automatically.
    //
    // Plain serializer options, not CoreJson.Options: the strict enum converter throws on an undefined enum
    // value (a rejected request can carry one), and an audit write must never fail because of how it is hashed.
    private static readonly JsonSerializerOptions HashOptions = new(JsonSerializerDefaults.Web);

    private static string Canonical(AuditEvent e)
    {
        var node = JsonSerializer.SerializeToNode(e, HashOptions)!.AsObject();
        node.Remove("hash");
        return node.ToJsonString();
    }

    // One tenant's events in stored order. Recomputes everything, so any edit to any field is caught.
    public static bool Verify(IReadOnlyList<AuditEvent> events)
    {
        var previous = Genesis;
        for (var i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e.Sequence != i + 1
                || e.TenantId != events[0].TenantId
                || e.PreviousHash != previous
                || e.Hash != Compute(previous, e))
                return false;
            previous = e.Hash;
        }
        return true;
    }
}
