namespace RegulatedWorkflow.Core.Actions;

public sealed class ActionExecutor
{
    // No authorization here: callers must have obtained an Authorized GateDecision (and written the
    // action.attempted audit event) first. Mock only, no I/O beyond the in-memory handler.
    public Task<ActionResult> ExecuteMockAction(
        ActionDefinition action,
        Domain.WorkflowRequest request,
        string? verifiedApprover,
        CancellationToken cancellationToken) =>
        action.Handler.HandleAsync(request, verifiedApprover, cancellationToken);
}
