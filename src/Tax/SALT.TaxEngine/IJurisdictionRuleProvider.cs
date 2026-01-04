using SALT.Domain;

namespace SALT.TaxEngine;

/// <summary>
/// Provider for loading state tax jurisdiction rules
/// </summary>
public interface IJurisdictionRuleProvider
{
    /// <summary>
    /// Gets the rule set for a specific version
    /// </summary>
    Task<RuleSet> GetRuleSetAsync(Guid ruleSetVersionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets rules for a specific state and effective date
    /// </summary>
    Task<StateRuleSet> GetStateRulesAsync(StateCode state, DateTime effectiveDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Complete rule set containing all 50 states
/// </summary>
public class RuleSet
{
    public Guid Id { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public Dictionary<StateCode, StateRuleSet> StateRules { get; set; } = new();
}

/// <summary>
/// Tax rules for a specific state
/// </summary>
public class StateRuleSet
{
    public StateCode State { get; set; }
    public decimal TaxRate { get; set; }
    public decimal MinimumTax { get; set; }
    public decimal NexusThreshold { get; set; }
    public ApportionmentFormula ApportionmentFormula { get; set; } = null!;
    public bool UsesFranchiseTax { get; set; }
    public decimal FranchiseTaxRate { get; set; }
    public List<TaxAdjustment> Addbacks { get; set; } = new();
    public List<TaxAdjustment> Deductions { get; set; } = new();
    public List<TaxCredit> AvailableCredits { get; set; } = new();
    public SalesSourcingMethod SalesSourcing { get; set; }
    public bool HasThrowbackRule { get; set; }
    public bool HasThrowoutRule { get; set; }
}

/// <summary>
/// Tax base adjustment (addback or deduction)
/// </summary>
public class TaxAdjustment
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool RequiresDocumentation { get; set; }
}

/// <summary>
/// Available tax credit
/// </summary>
public class TaxCredit
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Rate { get; set; }
    public bool IsRefundable { get; set; }
    public int? CarryforwardYears { get; set; }
    public int? CarrybackYears { get; set; }
}

/// <summary>
/// Sales sourcing methodology
/// </summary>
public enum SalesSourcingMethod
{
    /// <summary>
    /// Cost of performance (where the income-producing activity occurs)
    /// </summary>
    CostOfPerformance,

    /// <summary>
    /// Market-based sourcing (where the customer receives the benefit)
    /// </summary>
    MarketBased
}
