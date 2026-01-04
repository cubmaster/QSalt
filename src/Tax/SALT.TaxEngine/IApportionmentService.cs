using SALT.Domain;

namespace SALT.TaxEngine;

/// <summary>
/// Service for computing apportionment factors across states
/// </summary>
public interface IApportionmentService
{
    /// <summary>
    /// Computes the apportionment factor for a specific state
    /// </summary>
    ApportionmentResult ComputeFactor(
        StateFactor stateFactor,
        ApportionmentFormula formula,
        Dictionary<StateCode, StateFactor> allStateFactors);
}

/// <summary>
/// Result of apportionment calculation
/// </summary>
public class ApportionmentResult
{
    public decimal Factor { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Calculation { get; set; } = string.Empty;
    public List<string> Components { get; set; } = new();
}
