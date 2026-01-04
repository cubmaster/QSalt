using SALT.Domain;

namespace SALT.TaxEngine;

/// <summary>
/// Main service for computing tax calculations across multiple states
/// </summary>
public interface ITaxCalculationService
{
    /// <summary>
    /// Computes tax for a specific scenario with given decision variables
    /// </summary>
    Task<ScenarioResult> ComputeScenarioAsync(
        TaxCase taxCase,
        Scenario scenario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes baseline tax without any optimizations
    /// </summary>
    Task<ScenarioResult> ComputeBaselineAsync(
        TaxCase taxCase,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of a scenario tax calculation
/// </summary>
public class ScenarioResult
{
    public Guid ScenarioId { get; set; }
    public decimal TotalTax { get; set; }
    public decimal EffectiveRate { get; set; } // Total tax / taxable income
    public Dictionary<StateCode, StateResult> StateResults { get; set; } = new();
    public List<TaxCalculationStep> AuditTrail { get; set; } = new();
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}
