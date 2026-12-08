# Architecture

**One rule shapes everything: the model recommends, code authorizes.**
All security checks live in `RegulatedWorkflow.Core`, so every entry point (API, CLI, a future queue consumer)
gets identical enforcement.

## Components

```mermaid
flowchart TB
    API["Api (minimal API)<br/>identity from headers"]
    CLI["Cli (console, stretch)<br/>identity from flags"]

    subgraph CORE["RegulatedWorkflow.Core: every security rule lives here"]
        ORCH["WorkflowOrchestrator.RunWorkflowAsync"]
        EV["1. EvidenceService<br/>searchEvidence"]
        RISK["2. RiskEvaluator<br/>evaluateRisk"]
        GATE["3. ApprovalGate<br/>requestOrVerifyApproval"]
        AUD["4. AuditLog<br/>writeAuditEvent"]
        EXEC["5. ActionExecutor + ActionRegistry<br/>executeMockAction"]
        ORCH --> EV
        ORCH --> RISK
        ORCH --> GATE
        ORCH --> AUD
        ORCH --> EXEC
    end

    STORES[("In-memory singleton stores<br/>Evidence, Directory, Vendors, Audit, Idempotency<br/>every method takes tenantId")]

    API -->|WorkflowRequest| ORCH
    CLI -->|WorkflowRequest| ORCH
    CORE --> STORES
```

The CLI adapter, idempotency and the audit hash chain are stretch items (D17); the design includes them so the
production story is complete.

| Spec function | Component | Responsibility |
|---|---|---|
| `searchEvidence` | `EvidenceService.SearchEvidence` | Tenant policies + vendor documents, filtered by tenant; injection flags |
| `evaluateRisk` | `RiskEvaluator.EvaluateRisk` | Prompt builder, mock model (raw JSON), strict parser, deterministic rules |
| `requestOrVerifyApproval` | `ApprovalGate.RequestOrVerifyApproval` | Role check, approval threshold, approver verification |
| `writeAuditEvent` | `IAuditLog.WriteAuditEvent` | Append-only, per-tenant hash chain, IDs/codes/hashes only |
| `executeMockAction` | `ActionExecutor.ExecuteMockAction` + `ActionRegistry` | Idempotent execution of registered mock handlers |

## Request flow

```mermaid
sequenceDiagram
    autonumber
    participant A as Adapter (API or CLI)
    participant O as Orchestrator
    participant E as EvidenceService
    participant R as RiskEvaluator
    participant G as ApprovalGate
    participant L as AuditLog
    participant I as IdempotencyStore
    participant X as ActionHandler

    A->>O: WorkflowRequest (identity + question, vendorId, action, approvedBy)
    O->>E: Search(tenantId, vendorId)
    E-->>O: tenant-scoped evidence + injection flags
    O->>R: Evaluate(evidence, vendor)
    Note over R: prompt wraps evidence as data<br/>mock model returns raw JSON<br/>strict parse, rules escalate
    R-->>O: finalRisk = max(model, rules)
    O->>L: Append workflow.evaluated
    alt action requested
        O->>G: Evaluate(request, action, finalRisk)
        G-->>O: decision
        O->>L: Append action.attempted (decision)
        alt authorized
            O->>I: TryReserve(tenantId, key, fingerprint)
            alt reserved
                O->>X: Execute (mock)
                X-->>O: result
                O->>L: Append action.executed
                O->>I: Complete(result)
            else already completed
                O->>L: Append action.replayed
            end
        end
    end
    O-->>A: validated WorkflowResponse
```

## Trust boundary

```mermaid
flowchart LR
    subgraph UNTRUSTED["Untrusted"]
        U1["Evidence text"]
        U2["Model output"]
        U3["approvedBy"]
        U4["Idempotency-Key"]
        U5["Question text"]
    end
    subgraph CONTROLS["Controls"]
        C1["Wrapped as data<br/>rules never read free text"]
        C2["Strict parse, unknown fields rejected<br/>citations must be this run's docs"]
        C3["Directory check<br/>same tenant, approver role, not self"]
        C4["Tenant-scoped key<br/>request fingerprint"]
        C5["Prompt only, hashed in audit"]
    end
    subgraph TRUSTED["Deterministic code"]
        T1["Rules on metadata"]
        T2["finalRisk = max(model, rules)"]
        T3["ApprovalGate"]
        T4["Execute once per key"]
    end
    U1 --> C1 --> T1
    U2 --> C2 --> T2
    U3 --> C3 --> T3
    U4 --> C4 --> T4
    U5 --> C5
```

The worst a compromised model can cause is a false **block**, never a false **approval**.
What it can still do: miss a risk only a model would notice — that is why hard requirements live in rules.

## Approval gate

```mermaid
flowchart TD
    S["Action requested"] --> R{"Role may request?"}
    R -- no --> D["denied_unauthorized"]
    R -- yes --> T{"finalRisk >= threshold?"}
    T -- no --> EX["Audit action.attempted, then execute"]
    T -- yes --> P{"approvedBy given?"}
    P -- no --> B["blocked_pending_approval"]
    P -- yes --> V{"Approver valid?<br/>same tenant, approver role, not self"}
    V -- no --> IV["approval_invalid"]
    V -- yes --> EX
    EX --> OK["executed, once per key"]
```

## Idempotency

```mermaid
flowchart LR
    A["Authorized request<br/>(blocked never reserves)"] --> TR{"TryReserve<br/>(tenantId, key)"}
    TR -- new key --> N["Execute, audit, store result"]
    TR -- same key, same request, done --> RP["Return stored result<br/>idempotentReplay = true"]
    TR -- same key, running --> IP["409 in progress"]
    TR -- same key, different request --> MM["422 fingerprint mismatch"]
    N -- handler fails --> REL["Release key, audit action.failed"]
```

## Audit events per run

| Event | When |
|---|---|
| `workflow.evaluated` | Every run |
| `workflow.rejected` | Invalid input, unknown vendor |
| `action.attempted` | Every requested action, before any execution |
| `action.executed` / `action.failed` | After an authorized execution |
| `action.replayed` | Duplicate idempotency key |

## Production target

```mermaid
flowchart TB
    C["Client"] --> GW["API gateway<br/>TLS, WAF, per-tenant rate limits"]
    GW --> APP["Workflow API + Core<br/>identity from validated JWT claims"]
    APP --> DB[("Database<br/>row-level security")]
    APP --> AP["Approval service<br/>signed, expiring approvals"]
    APP --> LLM["LLM gateway<br/>schema-bound output, redaction, evals"]
    APP --> IDEM[("Idempotency store<br/>unique (tenant, key)")]
    DB --> OB["Transactional outbox"] --> WORM[("Append-only audit store<br/>WORM, hash-chained")] --> SIEM["SIEM, legal hold"]
    APP -.-> OTEL["OpenTelemetry<br/>traces, metrics, logs by runId"]
```

Core does not change: each interface (`IEvidenceStore`, `IAuditLog`, `IIdempotencyStore`, `IRiskModel`)
gets a production implementation registered in DI.
