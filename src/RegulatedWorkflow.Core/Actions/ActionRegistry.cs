namespace RegulatedWorkflow.Core.Actions;

public sealed class ActionRegistry
{
    private readonly Dictionary<string, ActionDefinition> _actions;

    // Ordinal, case-sensitive: "MarkVendorApproved" is not "markVendorApproved". An unknown name is denied.
    public ActionRegistry(IEnumerable<ActionDefinition> actions) =>
        _actions = actions.ToDictionary(a => a.Name, StringComparer.Ordinal);

    public ActionDefinition? Find(string name) => _actions.GetValueOrDefault(name);
}
