namespace SALT.Domain;

/// <summary>
/// Represents a versioned set of tax rules for all jurisdictions
/// </summary>
public class RuleSetVersion
{
    public Guid Id { get; set; }
    public string Version { get; set; } = string.Empty; // e.g., "2024.1.0"
    public DateTime EffectiveDate { get; set; }
    public DateTime? ExpirationDate { get; set; }

    public Dictionary<StateCode, StateRuleSet> StateRules { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public string? ChangeNotes { get; set; }
}

/// <summary>
/// Tax rules for a specific state
/// </summary>
public class StateRuleSet
{
    public StateCode State { get; set; }

    // Corporate income tax
    public decimal TaxRate { get; set; }
    public decimal? AlternativeMinimumTaxRate { get; set; }
    public ApportionmentFormula DefaultFormula { get; set; } = null!;

    // Nexus thresholds
    public NexusThresholds Nexus { get; set; } = null!;

    // Tax base modifications
    public List<AddbackRule> Addbacks { get; set; } = new();
    public List<DeductionRule> Deductions { get; set; } = new();

    // Tax credits
    public List<TaxCredit> AvailableCredits { get; set; } = new();

    // Sourcing rules
    public SourcingRules Sourcing { get; set; } = null!;

    // Filing requirements
    public decimal? MinimumTax { get; set; }
    public FilingFrequency FilingFrequency { get; set; } = FilingFrequency.Annual;
}

/// <summary>
/// Nexus threshold rules for a state
/// </summary>
public class NexusThresholds
{
    public decimal? EconomicPresenceRevenue { get; set; }      // e.g., $500,000
    public int? EconomicPresenceTransactions { get; set; }      // e.g., 200 transactions
    public bool RequiresPhysicalPresence { get; set; }
    public DateTime EffectiveDate { get; set; }
}

/// <summary>
/// Rule for adding back amounts to federal taxable income
/// </summary>
public class AddbackRule
{
    public string Code { get; set; } = string.Empty;  // e.g., "CA-ADD-001"
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsMandatory { get; set; }
}

/// <summary>
/// Rule for deducting amounts from taxable income
/// </summary>
public class DeductionRule
{
    public string Code { get; set; } = string.Empty;  // e.g., "CA-DED-001"
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Limitation { get; set; }  // e.g., "50% of taxable income"
}

/// <summary>
/// Available tax credit
/// </summary>
public class TaxCredit
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsRefundable { get; set; }
    public string? CarryForwardPeriod { get; set; }  // e.g., "Unlimited", "5 years"
    public decimal? MaximumAmount { get; set; }
}

/// <summary>
/// Rules for sourcing sales revenue to states
/// </summary>
public class SourcingRules
{
    public SourcingMethod DefaultMethod { get; set; } = SourcingMethod.MarketBased;
    public bool UseMarketBasedForServices { get; set; } = true;
    public bool UseMarketBasedForIntangibles { get; set; } = true;
}

/// <summary>
/// Method for sourcing revenue to states
/// </summary>
public enum SourcingMethod
{
    CostOfPerformance,  // Where services performed
    MarketBased         // Where customer located
}

/// <summary>
/// How frequently returns must be filed
/// </summary>
public enum FilingFrequency
{
    Monthly,
    Quarterly,
    Annual
}
