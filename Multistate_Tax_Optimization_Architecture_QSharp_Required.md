# Multistate Tax Optimization System – Detailed Architecture (Q# REQUIRED)

## 1. Purpose and Scope

This document describes the **target architecture** for a multistate corporate tax optimization system in which **Q# is a mandatory component of every optimization run**.

The system:
- Ingests multistate apportionment data
- Computes deterministic baseline and alternative tax outcomes
- Uses **Q#-driven optimization** to search the decision space
- Uses classical C# tax computation for exact scoring and compliance
- Provides full, step-by-step explainability through a chat-based UI

The system is designed for **corporate tax professionals**, supports **all U.S. states**, and is initially developed locally with a clear path to **Azure deployment**.

---

## 2. Architectural Principles

- **Quantum-first optimization**: Q# is always invoked
- **Classical certainty**: all tax math is deterministic and auditable
- **Explainability-first**: every quantum and classical step is traceable
- **Jurisdiction isolation**: state rules are modular and versioned
- **Reproducibility**: every run can be replayed exactly

---

## 3. High-Level System Overview

### Core Layers
1. **Angular Chat UI**
2. **ASP.NET Core API / Orchestration Layer**
3. **Tax Computation Engine (C#)**
4. **Quantum Optimization Core (Q# – Required)**
5. **Data & Rules Storage**

---

## 4. Front-End Architecture (Angular)

### Responsibilities
- Accept user prompts and clarifications
- Upload apportionment files (CSV/XLSX)
- Render streamed explainability events
- Display final recommendations and scenario comparisons

### Key UI Components
- `ChatShellComponent`
- `FileUploadComponent`
- `QuantumTracePanelComponent`
- `StateResultCardComponent`
- `ScenarioComparisonTableComponent`

### Example UI Event Rendering
```json
{
  "eventType": "QuantumIterationCompleted",
  "iteration": 3,
  "candidatesReturned": 12,
  "objectiveProxy": "Minimize weighted state tax exposure"
}
```

---

## 5. API & Orchestration Layer (ASP.NET Core)

### Core Responsibilities
- Case lifecycle management
- Input validation and canonicalization
- **Quantum problem compilation**
- Optimization orchestration
- Streaming explainability events (SSE)

### Required Services
- `TaxCaseController`
- `OptimizationController`
- `OptimizationProblemCompiler`
- `QuantumSolverService`
- `ExplainabilityEventPublisher`

### Example Endpoint
```http
POST /api/taxcase/{id}/optimize
```

---

## 6. Canonical Domain Model

### TaxCase (Simplified)
```csharp
public class TaxCase {
    public EntityGroup Group { get; set; }
    public IReadOnlyList<StateFactor> Factors { get; set; }
    public TaxYear Year { get; set; }
    public RuleSetVersion RuleSet { get; set; }
}
```

### Scenario (Decision Vector)
```csharp
public class Scenario {
    public bool UseThrowbackRule { get; set; }
    public SalesSourcingMethod CaSourcing { get; set; }
    public FilingMethod IlFiling { get; set; }
}
```

---

## 7. Quantum Optimization Core (Q# – Mandatory)

### Role of Q#
Q# is responsible for **searching the decision space** of legally permissible tax positions. Every optimization run invokes Q# to generate candidate scenarios.

### What Q# Does
- Encodes filing elections and sourcing positions as qubits
- Enforces constraints via penalties or feasibility oracles
- Searches for low-cost (low-tax) candidate solutions
- Returns ranked candidate bitstrings

### What Q# Does NOT Do
- Perform exact tax computations
- Apply detailed jurisdiction rules
- Produce final tax liability numbers

---

## 8. Quantum Problem Compilation (C# → Q#)

### OptimizationProblemCompiler Responsibilities
- Map scenario variables → qubit indices
- Encode constraints (legal, consistency, dependency)
- Define objective proxy (approximation of total tax)
- Produce a Q#-consumable problem definition

### Example Mapping
| Decision | Type | Qubit |
|--------|------|-------|
| CA Market Sourcing | Bool | q0 |
| NY Throwback | Bool | q1 |
| IL Combined Filing | Bool | q2 |

---

## 9. Q# Solver Execution Model

### Supported Quantum Patterns
- Grover-style constrained search
- QAOA-style heuristic optimization
- Amplitude estimation for objective proxy ranking

### Q# Operation Example
```qsharp
operation FindOptimalScenarios(problem : OptimizationProblem)
    : ResultVector[] {
    // Quantum search logic
}
```

### Q# Output Contract
- `Bitstring[] Candidates`
- Optional proxy scores
- Diagnostics (iterations, depth, shots)

---

## 10. Tax Evaluation Pipeline (Classical, Deterministic)

### Execution Steps
1. Decode bitstring → Scenario
2. Validate legality
3. Apply jurisdiction-specific apportionment
4. Compute tax base
5. Apply credits, NOLs, caps
6. Aggregate total tax

### Example Trace Event
```json
{
  "eventType": "ScenarioEvaluated",
  "scenarioId": "Q3-C7",
  "totalTax": 4820000,
  "deltaFromBaseline": -615000
}
```

---

## 11. Optimization Loop (Quantum-in-the-Loop)

### Mandatory Loop
1. Compute baseline
2. Compile optimization problem
3. Invoke Q# solver
4. Evaluate candidates classically
5. Update bounds and constraints
6. Recompile and repeat
7. Select optimal scenario

Q# **must be invoked at least once per iteration**.

---

## 12. Explainability & Event Streaming

### Explainability Requirements
- Show variable-to-qubit mapping
- Show objective proxy vs actual tax
- Explain constraint penalties
- Explain why final scenario was chosen

### Event Categories
- `QuantumProblemCompiled`
- `QuantumSolverInvoked`
- `QuantumCandidatesReturned`
- `ScenarioEvaluated`
- `OptimizationConverged`

---

## 13. Data Architecture

### Datastores
- **Rules**: versioned jurisdiction rules
- **Runs**: optimization runs
- **Scenarios**: decision vectors and scores
- **TraceEvents**: immutable explainability log
- **Files**: apportionment uploads

---

## 14. Deployment Architecture

### Local Development
- Angular dev server
- ASP.NET Core (Kestrel)
- Q# simulator
- SQLite
- Local filesystem / Azurite

### Azure Target
- Azure Static Web Apps
- Azure App Service / Container Apps
- Azure Quantum (future hardware)
- Azure SQL
- Blob Storage
- Application Insights

---

## 15. Repository Structure

```text
src/
 ├─ Web/ChatUi.Angular
 ├─ Api/SALT.Api
 ├─ Core/SALT.Domain
 ├─ Tax/SALT.TaxEngine
 ├─ Tax/SALT.Jurisdictions.*
 ├─ Optimization/SALT.Optimization.Compiler
 ├─ Optimization/SALT.Optimization.Quantum
 ├─ Optimization/SALT.Optimization.Orchestrator
 └─ Infrastructure/SALT.Persistence
```

---

## 16. Incremental Delivery Roadmap

1. Canonical ingestion + baseline computation
2. Jurisdiction engine correctness
3. Quantum problem compiler
4. Q# solver integration (simulator)
5. Explainability streaming
6. Azure Quantum readiness

---

## 17. Conclusion

This architecture ensures:
- **Q# is mandatory and central**
- Tax results remain correct, explainable, and defensible
- The system scales with future quantum hardware
- Corporate tax professionals can trust and understand every recommendation
