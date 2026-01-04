using SALT.Domain;

namespace SALT.Optimization.Compiler;

/// <summary>
/// Represents a tax optimization problem encoded for quantum solving
/// </summary>
public class OptimizationProblem
{
    /// <summary>
    /// Unique identifier for this optimization problem
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The tax case being optimized
    /// </summary>
    public Guid TaxCaseId { get; set; }

    /// <summary>
    /// Number of qubits required for this problem
    /// </summary>
    public int QubitCount { get; set; }

    /// <summary>
    /// Total search space size (2^n possibilities)
    /// </summary>
    public long SearchSpaceSize { get; set; }

    /// <summary>
    /// Decision variables mapped to qubits
    /// </summary>
    public List<QuantumVariable> Variables { get; set; } = new();

    /// <summary>
    /// Legal constraints that must be satisfied
    /// </summary>
    public List<Constraint> Constraints { get; set; } = new();

    /// <summary>
    /// Objective function coefficients for the quantum circuit
    /// </summary>
    public ObjectiveFunction Objective { get; set; } = new();

    /// <summary>
    /// Metadata about the compilation
    /// </summary>
    public CompilationMetadata Metadata { get; set; } = new();
}

/// <summary>
/// A decision variable encoded as qubits
/// </summary>
public class QuantumVariable
{
    /// <summary>
    /// Variable name (e.g., "CA_ThrowbackElection")
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable description
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// State code this variable applies to
    /// </summary>
    public StateCode? State { get; set; }

    /// <summary>
    /// Type of decision
    /// </summary>
    public QuantumVariableType Type { get; set; }

    /// <summary>
    /// Starting qubit index for this variable
    /// </summary>
    public int QubitStartIndex { get; set; }

    /// <summary>
    /// Number of qubits needed (1 for boolean, log2(n) for enum with n values)
    /// </summary>
    public int QubitCount { get; set; }

    /// <summary>
    /// Possible values this variable can take
    /// </summary>
    public List<string> PossibleValues { get; set; } = new();

    /// <summary>
    /// Legal basis or tax code reference
    /// </summary>
    public string LegalBasis { get; set; } = string.Empty;
}

public enum QuantumVariableType
{
    /// <summary>
    /// Boolean decision (1 qubit)
    /// </summary>
    Boolean,

    /// <summary>
    /// Enumerated choice (log2(n) qubits for n choices)
    /// </summary>
    Enumeration,

    /// <summary>
    /// Discrete integer value
    /// </summary>
    Integer
}

/// <summary>
/// A constraint that must be satisfied
/// </summary>
public class Constraint
{
    /// <summary>
    /// Constraint identifier
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Constraint type
    /// </summary>
    public ConstraintType Type { get; set; }

    /// <summary>
    /// Variables involved in this constraint
    /// </summary>
    public List<string> InvolvedVariables { get; set; } = new();

    /// <summary>
    /// Constraint expression
    /// </summary>
    public string Expression { get; set; } = string.Empty;

    /// <summary>
    /// Penalty weight for violating this constraint
    /// </summary>
    public double PenaltyWeight { get; set; } = 1000.0;
}

public enum ConstraintType
{
    /// <summary>
    /// Hard constraint - must be satisfied
    /// </summary>
    Hard,

    /// <summary>
    /// Soft constraint - preferred but not required
    /// </summary>
    Soft,

    /// <summary>
    /// Mutual exclusion - only one of several options
    /// </summary>
    MutualExclusion
}

/// <summary>
/// Objective function for minimizing tax liability
/// </summary>
public class ObjectiveFunction
{
    /// <summary>
    /// Linear coefficients (variable index → coefficient)
    /// </summary>
    public Dictionary<int, double> LinearCoefficients { get; set; } = new();

    /// <summary>
    /// Quadratic coefficients ((var1, var2) → coefficient)
    /// </summary>
    public Dictionary<(int, int), double> QuadraticCoefficients { get; set; } = new();

    /// <summary>
    /// Constant offset
    /// </summary>
    public double Constant { get; set; }

    /// <summary>
    /// Simplified expression for the quantum circuit
    /// </summary>
    public string Expression { get; set; } = string.Empty;
}

/// <summary>
/// Metadata about the compilation process
/// </summary>
public class CompilationMetadata
{
    /// <summary>
    /// When the problem was compiled
    /// </summary>
    public DateTime CompiledAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Compiler version
    /// </summary>
    public string CompilerVersion { get; set; } = "1.0.0";

    /// <summary>
    /// Estimated baseline tax (for comparison)
    /// </summary>
    public decimal EstimatedBaselineTax { get; set; }

    /// <summary>
    /// Number of states with nexus
    /// </summary>
    public int StatesWithNexus { get; set; }

    /// <summary>
    /// Compilation time in milliseconds
    /// </summary>
    public long CompilationTimeMs { get; set; }

    /// <summary>
    /// Additional notes
    /// </summary>
    public string Notes { get; set; } = string.Empty;
}
