namespace SALT.Domain;

/// <summary>
/// Represents the detailed tax calculation results for a single state
/// </summary>
public class StateResult
{
    public StateCode State { get; set; }

    // Apportionment
    public decimal ApportionmentFactor { get; set; }
    public decimal ApportionedIncome { get; set; }
    public ApportionmentFormula FormulaUsed { get; set; } = null!;

    // Tax calculation
    public decimal TaxableIncome { get; set; }
    public decimal TaxBeforeCredits { get; set; }
    public decimal Credits { get; set; }
    public decimal NetTax { get; set; }

    // Audit trail
    public List<TaxCalculationStep> AuditTrail { get; set; } = new();
}

/// <summary>
/// Individual step in the tax calculation process for audit trail
/// </summary>
public class TaxCalculationStep
{
    public string StepName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
    public string Formula { get; set; } = string.Empty;
    public string RuleReference { get; set; } = string.Empty; // Reference to state tax code
}

/// <summary>
/// Apportionment formula used for a state
/// </summary>
public class ApportionmentFormula
{
    public FormulaType Type { get; set; }

    // Weights (should sum to 1.0)
    public decimal? SalesWeight { get; set; }
    public decimal? PropertyWeight { get; set; }
    public decimal? PayrollWeight { get; set; }

    // Special rules
    public bool ThrowbackRule { get; set; }      // Throwback sales from non-taxing states
    public bool ThrowoutRule { get; set; }       // Throwout sales from non-taxing states
    public bool MarketBasedSourcing { get; set; } // Market-based vs. cost-of-performance

    public string Description => Type switch
    {
        FormulaType.SingleSales => "Single-Sales Factor",
        FormulaType.ThreeFactor => $"Three-Factor ({SalesWeight:P0}/{PropertyWeight:P0}/{PayrollWeight:P0})",
        FormulaType.DoubleWeightedSales => "Double-Weighted Sales Factor",
        FormulaType.Custom => "Custom Formula",
        _ => "Unknown"
    };
}

/// <summary>
/// Type of apportionment formula
/// </summary>
public enum FormulaType
{
    SingleSales,           // 100% sales (e.g., California)
    ThreeFactor,           // Sales, property, payroll (traditional)
    DoubleWeightedSales,   // Sales counted twice
    Custom                 // State-specific formula
}
