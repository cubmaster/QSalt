namespace SALT.Domain;

/// <summary>
/// Represents a tax optimization scenario with specific decision variables
/// that can be evaluated to find optimal tax outcomes
/// </summary>
public class Scenario
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid TaxCaseId { get; set; }

    // Decision variables (encoded as qubits in quantum optimization)
    public Dictionary<string, DecisionVariable> Decisions { get; set; } = new();

    // Computed results after tax calculation
    public decimal TotalTax { get; set; }
    public Dictionary<StateCode, StateResult> StateResults { get; set; } = new();

    public ScenarioMetadata Metadata { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Individual decision variable in a scenario (maps to quantum qubits)
/// </summary>
public class DecisionVariable
{
    public string Name { get; set; } = string.Empty;
    public DecisionType Type { get; set; }
    public object Value { get; set; } = null!;
    public int? QubitIndex { get; set; } // For quantum encoding
    public string LegalBasis { get; set; } = string.Empty; // Legal justification for this choice
}

/// <summary>
/// Type of decision variable for tax optimization
/// </summary>
public enum DecisionType
{
    Boolean,      // e.g., apply throwback rule or not
    Enumeration,  // e.g., filing method (separate, combined, consolidated)
    Numeric       // e.g., allocation percentage
}

/// <summary>
/// Metadata about how a scenario was generated and evaluated
/// </summary>
public class ScenarioMetadata
{
    public string Source { get; set; } = string.Empty; // e.g., "QuantumSolver", "Manual", "Baseline"
    public string? QuantumBitstring { get; set; } // Quantum bitstring representation
    public int? QuantumIteration { get; set; }
    public decimal? DeltaFromBaseline { get; set; } // Tax savings compared to baseline

    // Evaluation results
    public decimal TotalTax { get; set; }
    public decimal Savings { get; set; }
    public decimal EffectiveRate { get; set; }

    // Baseline scenario flag
    public bool IsBaseline { get; set; }

    // Timestamps
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
