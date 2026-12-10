using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using RegulatedWorkflow.Core;
using RegulatedWorkflow.Core.Actions;
using RegulatedWorkflow.Core.Audit;
using RegulatedWorkflow.Core.Domain;
using RegulatedWorkflow.Core.Evidence;
using RegulatedWorkflow.Core.Risk;
using RegulatedWorkflow.Core.Stores;
using RegulatedWorkflow.Core.Workflow;

namespace RegulatedWorkflow.Tests;

public sealed class CapturingLogger<T> : ILogger<T>
{
    public List<string> Lines { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        Lines.Add(formatter(state, exception) + (exception is null ? "" : " " + exception));
}

// Wraps a real handler so tests can count calls and see what had been audited when it ran.
public sealed class DecoratingHandler(IActionHandler inner, Func<WorkflowRequest, Task>? onCall = null) : IActionHandler
{
    public int Calls { get; private set; }

    public async Task<ActionResult> HandleAsync(WorkflowRequest request, string? verifiedApprover, CancellationToken cancellationToken)
    {
        Calls++;
        if (onCall is not null) await onCall(request);
        return await inner.HandleAsync(request, verifiedApprover, cancellationToken);
    }
}

public sealed class ThrowingHandler(string message) : IActionHandler
{
    public Task<ActionResult> HandleAsync(WorkflowRequest request, string? verifiedApprover, CancellationToken cancellationToken) =>
        throw new InvalidOperationException(message);
}

// Fails the Nth write (1-based) and passes the rest through.
public sealed class FailingAuditLog(IAuditLog inner, int failOnWrite) : IAuditLog
{
    private int _writes;

    public Task<AuditEvent> WriteAuditEvent(NewAuditEvent auditEvent, CancellationToken cancellationToken) =>
        ++_writes == failOnWrite
            ? throw new InvalidOperationException("audit store unavailable")
            : inner.WriteAuditEvent(auditEvent, cancellationToken);

    public Task<IReadOnlyList<AuditEvent>> Query(string tenantId, CancellationToken cancellationToken) =>
        inner.Query(tenantId, cancellationToken);

    public Task<bool> VerifyChain(string tenantId, CancellationToken cancellationToken) =>
        inner.VerifyChain(tenantId, cancellationToken);
}

// One place to build the whole pipeline so each test stays short.
internal sealed class OrchestratorHost
{
    public WorkflowOrchestrator Orchestrator { get; }
    public InMemoryVendorStore Vendors { get; } = new(SeedData.Vendors);
    public InMemoryAuditLog Audit { get; } = new(new FakeTimeProvider(new DateTimeOffset(2026, 12, 9, 9, 0, 0, TimeSpan.Zero)));
    public DecoratingHandler Handler { get; }
    public CapturingLogger<WorkflowOrchestrator> Logger { get; } = new();
    public List<AuditEventType> TypesSeenByHandler { get; } = [];

    private OrchestratorHost(IRiskModel model, IActionHandler? innerHandler, Func<IAuditLog, IAuditLog>? wrapAudit)
    {
        Handler = new DecoratingHandler(
            innerHandler ?? new MarkVendorApprovedHandler(Vendors),
            async request => TypesSeenByHandler.AddRange((await Audit.Query(request.TenantId, default)).Select(e => e.Type)));

        var registry = new ActionRegistry([ActionTestHost.MarkVendorApproved(Handler)]);
        Orchestrator = new WorkflowOrchestrator(
            new EvidenceService(Vendors, new InMemoryEvidenceStore(SeedData.Documents), new InjectionDetector()),
            new RiskEvaluator(model, new RiskPromptBuilder(), new RiskOutputParser(), new RiskRules()),
            new ApprovalGate(new InMemoryDirectoryStore(SeedData.Users)),
            new ActionExecutor(),
            registry,
            Vendors,
            wrapAudit is null ? Audit : wrapAudit(Audit),
            new WorkflowResponseValidator(),
            Logger);
    }

    public static OrchestratorHost Create(
        IRiskModel? model = null, IActionHandler? innerHandler = null, Func<IAuditLog, IAuditLog>? wrapAudit = null) =>
        new(model ?? new MockRiskModel(), innerHandler, wrapAudit);

    public Task<WorkflowResult> Run(WorkflowRequest request, CancellationToken ct = default) =>
        Orchestrator.RunWorkflowAsync(request, ct);

    public async Task<WorkflowResponse> RunCompleted(WorkflowRequest request) =>
        Assert.IsType<WorkflowResult.Completed>(await Run(request)).Response;

    public async Task<IReadOnlyList<AuditEvent>> Events(string tenantId) => await Audit.Query(tenantId, default);

    public VendorStatus Status(string tenantId, string vendorId) => Vendors.Find(tenantId, vendorId)!.Status;
}
