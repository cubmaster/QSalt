using SALT.Domain;

namespace SALT.TaxEngine;

public class ApportionmentService : IApportionmentService
{
    public ApportionmentResult ComputeFactor(
        StateFactor stateFactor,
        ApportionmentFormula formula,
        Dictionary<StateCode, StateFactor> allStateFactors)
    {
        // Calculate totals across all states
        var totalRevenue = allStateFactors.Values.Sum(sf => sf.Revenue);
        var totalProperty = allStateFactors.Values.Sum(sf => sf.Property);
        var totalPayroll = allStateFactors.Values.Sum(sf => sf.Payroll);

        // Prevent division by zero
        if (totalRevenue == 0 && totalProperty == 0 && totalPayroll == 0)
        {
            return new ApportionmentResult
            {
                Factor = 0,
                Method = "No Activity",
                Calculation = "No apportionable income"
            };
        }

        return formula.Type switch
        {
            FormulaType.SingleSales => ComputeSingleSalesFactor(
                stateFactor, totalRevenue, formula),

            FormulaType.ThreeFactor => ComputeThreeFactorFormula(
                stateFactor, totalRevenue, totalProperty, totalPayroll, formula),

            FormulaType.DoubleWeightedSales => ComputeDoubleWeightedSales(
                stateFactor, totalRevenue, totalProperty, totalPayroll, formula),

            _ => throw new NotSupportedException($"Formula type {formula.Type} not supported")
        };
    }

    private ApportionmentResult ComputeSingleSalesFactor(
        StateFactor stateFactor,
        decimal totalRevenue,
        ApportionmentFormula formula)
    {
        if (totalRevenue == 0)
        {
            return new ApportionmentResult
            {
                Factor = 0,
                Method = "Single-Sales Factor",
                Calculation = "No sales revenue"
            };
        }

        var salesFactor = stateFactor.Revenue / totalRevenue;

        return new ApportionmentResult
        {
            Factor = salesFactor,
            Method = "Single-Sales Factor",
            Calculation = $"{stateFactor.Revenue:C} / {totalRevenue:C} = {salesFactor:P4}",
            Components = new List<string>
            {
                $"Sales Factor: {salesFactor:P4}"
            }
        };
    }

    private ApportionmentResult ComputeThreeFactorFormula(
        StateFactor stateFactor,
        decimal totalRevenue,
        decimal totalProperty,
        decimal totalPayroll,
        ApportionmentFormula formula)
    {
        var salesFactor = totalRevenue > 0 ? stateFactor.Revenue / totalRevenue : 0;
        var propertyFactor = totalProperty > 0 ? stateFactor.Property / totalProperty : 0;
        var payrollFactor = totalPayroll > 0 ? stateFactor.Payroll / totalPayroll : 0;

        // Default equal weighting if not specified
        var salesWeight = formula.SalesWeight ?? 0.3333m;
        var propertyWeight = formula.PropertyWeight ?? 0.3333m;
        var payrollWeight = formula.PayrollWeight ?? 0.3334m;

        var weightedFactor =
            (salesFactor * salesWeight) +
            (propertyFactor * propertyWeight) +
            (payrollFactor * payrollWeight);

        return new ApportionmentResult
        {
            Factor = weightedFactor,
            Method = $"Three-Factor ({salesWeight:P0}/{propertyWeight:P0}/{payrollWeight:P0})",
            Calculation = $"Weighted average = {weightedFactor:P4}",
            Components = new List<string>
            {
                $"Sales: {salesFactor:P4} × {salesWeight:P0} = {salesFactor * salesWeight:P4}",
                $"Property: {propertyFactor:P4} × {propertyWeight:P0} = {propertyFactor * propertyWeight:P4}",
                $"Payroll: {payrollFactor:P4} × {payrollWeight:P0} = {payrollFactor * payrollWeight:P4}"
            }
        };
    }

    private ApportionmentResult ComputeDoubleWeightedSales(
        StateFactor stateFactor,
        decimal totalRevenue,
        decimal totalProperty,
        decimal totalPayroll,
        ApportionmentFormula formula)
    {
        var salesFactor = totalRevenue > 0 ? stateFactor.Revenue / totalRevenue : 0;
        var propertyFactor = totalProperty > 0 ? stateFactor.Property / totalProperty : 0;
        var payrollFactor = totalPayroll > 0 ? stateFactor.Payroll / totalPayroll : 0;

        // Double-weighted sales: (Sales × 2 + Property + Payroll) / 4
        var weightedFactor = (salesFactor * 2 + propertyFactor + payrollFactor) / 4;

        return new ApportionmentResult
        {
            Factor = weightedFactor,
            Method = "Double-Weighted Sales Factor",
            Calculation = $"(Sales×2 + Property + Payroll) / 4 = {weightedFactor:P4}",
            Components = new List<string>
            {
                $"Sales: {salesFactor:P4} × 2 = {salesFactor * 2:P4}",
                $"Property: {propertyFactor:P4}",
                $"Payroll: {payrollFactor:P4}",
                $"Sum / 4 = {weightedFactor:P4}"
            }
        };
    }
}
