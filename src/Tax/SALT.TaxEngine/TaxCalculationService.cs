using SALT.Domain;
using Microsoft.Extensions.Logging;

namespace SALT.TaxEngine;

public class TaxCalculationService : ITaxCalculationService
{
    private readonly IApportionmentService _apportionmentService;
    private readonly IJurisdictionRuleProvider _ruleProvider;
    private readonly ILogger<TaxCalculationService> _logger;

    public TaxCalculationService(
        IApportionmentService apportionmentService,
        IJurisdictionRuleProvider ruleProvider,
        ILogger<TaxCalculationService> logger)
    {
        _apportionmentService = apportionmentService;
        _ruleProvider = ruleProvider;
        _logger = logger;
    }

    public async Task<ScenarioResult> ComputeScenarioAsync(
        TaxCase taxCase,
        Scenario scenario,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Computing tax for scenario {ScenarioId} in case {CaseId}",
            scenario.Id,
            taxCase.Id);

        var stateResults = new Dictionary<StateCode, StateResult>();
        decimal totalTax = 0;

        // Get rule set for this tax year
        var ruleSet = await _ruleProvider.GetRuleSetAsync(
            taxCase.RuleSetVersionId,
            cancellationToken);

        // Process each state where we have factors (potential nexus)
        foreach (var stateFactor in taxCase.StateFactors)
        {
            var stateRules = ruleSet.StateRules[stateFactor.State];

            // Determine if nexus exists
            var hasNexus = DetermineNexus(stateFactor, stateRules, scenario);

            if (!hasNexus)
            {
                stateResults[stateFactor.State] = new StateResult
                {
                    State = stateFactor.State,
                    ApportionmentFactor = 0,
                    ApportionedIncome = 0,
                    TaxableIncome = 0,
                    TaxBeforeCredits = 0,
                    Credits = 0,
                    NetTax = 0,
                    FormulaUsed = stateRules.ApportionmentFormula,
                    AuditTrail = new List<TaxCalculationStep>
                    {
                        new TaxCalculationStep
                        {
                            StepName = "Nexus Determination",
                            Description = "No nexus established in this state",
                            Formula = $"Revenue {stateFactor.Revenue:C} < Threshold {stateRules.NexusThreshold:C}"
                        }
                    }
                };
                continue;
            }

            // Compute apportionment factor
            var apportionmentResult = _apportionmentService.ComputeFactor(
                stateFactor,
                stateRules.ApportionmentFormula,
                taxCase.StateFactors.ToDictionary(sf => sf.State, sf => sf));

            // Apply scenario-specific decisions to tax base
            var taxableIncome = ComputeStateTaxableIncome(
                taxCase.EntityGroup.FederalTaxableIncome,
                stateFactor.State,
                stateRules,
                scenario);

            // Apportion income to this state
            var apportionedIncome = taxableIncome * apportionmentResult.Factor;

            // Compute state tax liability
            var stateTax = ComputeStateTax(
                apportionedIncome,
                stateRules,
                scenario,
                stateFactor.State);

            // Apply credits
            var credits = ComputeCredits(stateTax, stateRules, scenario, stateFactor.State);
            var netTax = Math.Max(stateTax - credits, stateRules.MinimumTax);

            totalTax += netTax;

            stateResults[stateFactor.State] = new StateResult
            {
                State = stateFactor.State,
                ApportionmentFactor = apportionmentResult.Factor,
                TaxableIncome = taxableIncome,
                ApportionedIncome = apportionedIncome,
                TaxBeforeCredits = stateTax,
                Credits = credits,
                NetTax = netTax,
                FormulaUsed = stateRules.ApportionmentFormula,
                AuditTrail = BuildAuditTrail(
                    stateFactor,
                    stateRules,
                    apportionmentResult,
                    taxableIncome,
                    apportionedIncome,
                    stateTax,
                    credits,
                    netTax,
                    scenario)
            };
        }

        return new ScenarioResult
        {
            ScenarioId = scenario.Id,
            TotalTax = totalTax,
            StateResults = stateResults,
            CalculatedAt = DateTime.UtcNow
        };
    }

    public async Task<ScenarioResult> ComputeBaselineAsync(
        TaxCase taxCase,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Computing baseline tax for case {CaseId}",
            taxCase.Id);

        // Create a baseline scenario with no optimization decisions
        var baselineScenario = new Scenario
        {
            Id = Guid.NewGuid(),
            Name = "Baseline (No Optimization)",
            TaxCaseId = taxCase.Id,
            Decisions = new Dictionary<string, DecisionVariable>(),
            Metadata = new ScenarioMetadata
            {
                Source = "Baseline"
            }
        };

        return await ComputeScenarioAsync(taxCase, baselineScenario, cancellationToken);
    }

    private bool DetermineNexus(
        StateFactor stateFactor,
        StateRuleSet stateRules,
        Scenario scenario)
    {
        // If already marked as having nexus, trust that
        if (stateFactor.HasNexus)
            return true;

        // Check economic nexus threshold
        if (stateFactor.Revenue >= stateRules.NexusThreshold)
        {
            _logger.LogInformation(
                "Economic nexus established in {State}: Revenue {Revenue:C} >= Threshold {Threshold:C}",
                stateFactor.State,
                stateFactor.Revenue,
                stateRules.NexusThreshold);
            return true;
        }

        // Check physical presence indicators
        if (stateFactor.Property > 0 || stateFactor.Payroll > 0)
        {
            _logger.LogInformation(
                "Physical presence nexus in {State}: Property {Property:C}, Payroll {Payroll:C}",
                stateFactor.State,
                stateFactor.Property,
                stateFactor.Payroll);
            return true;
        }

        return false;
    }

    private decimal ComputeStateTaxableIncome(
        decimal federalTaxableIncome,
        StateCode state,
        StateRuleSet stateRules,
        Scenario scenario)
    {
        var stateTaxableIncome = federalTaxableIncome;

        // Apply state-specific addbacks
        foreach (var addback in stateRules.Addbacks)
        {
            // Check if scenario has a decision about this addback
            var decisionKey = $"{state}_Addback_{addback.Code}";
            if (scenario.Decisions.TryGetValue(decisionKey, out var decision))
            {
                if (decision.Value is decimal addbackAmount)
                {
                    stateTaxableIncome += addbackAmount;
                    _logger.LogDebug(
                        "Applied addback {Code} in {State}: {Amount:C}",
                        addback.Code,
                        state,
                        addbackAmount);
                }
            }
        }

        // Apply state-specific deductions
        foreach (var deduction in stateRules.Deductions)
        {
            var decisionKey = $"{state}_Deduction_{deduction.Code}";
            if (scenario.Decisions.TryGetValue(decisionKey, out var decision))
            {
                if (decision.Value is decimal deductionAmount)
                {
                    stateTaxableIncome -= deductionAmount;
                    _logger.LogDebug(
                        "Applied deduction {Code} in {State}: {Amount:C}",
                        deduction.Code,
                        state,
                        deductionAmount);
                }
            }
        }

        return stateTaxableIncome;
    }

    private decimal ComputeStateTax(
        decimal apportionedIncome,
        StateRuleSet stateRules,
        Scenario scenario,
        StateCode state)
    {
        // Handle states with special tax calculations (e.g., Texas margin tax)
        if (stateRules.UsesFranchiseTax)
        {
            return ComputeFranchiseTax(apportionedIncome, stateRules, scenario, state);
        }

        // Standard income tax calculation
        var tax = apportionedIncome * stateRules.TaxRate;

        // Ensure minimum tax is met
        return Math.Max(tax, stateRules.MinimumTax);
    }

    private decimal ComputeFranchiseTax(
        decimal apportionedRevenue,
        StateRuleSet stateRules,
        Scenario scenario,
        StateCode state)
    {
        // Texas-style margin tax calculation
        // This is a simplified version - actual implementation would be more complex

        var decisionKey = $"{state}_MarginMethod";
        if (!scenario.Decisions.TryGetValue(decisionKey, out var decision))
        {
            // Default to revenue * 70% method
            var margin = apportionedRevenue * 0.70m;
            return margin * stateRules.FranchiseTaxRate;
        }

        var marginMethod = decision.Value?.ToString() ?? "Revenue70Percent";

        decimal taxableMargin = marginMethod switch
        {
            "RevenueLessCOGS" => ComputeMarginLessCOGS(apportionedRevenue, scenario, state),
            "RevenueLessCompensation" => ComputeMarginLessCompensation(apportionedRevenue, scenario, state),
            "Revenue70Percent" => apportionedRevenue * 0.70m,
            _ => apportionedRevenue * 0.70m
        };

        return taxableMargin * stateRules.FranchiseTaxRate;
    }

    private decimal ComputeMarginLessCOGS(decimal revenue, Scenario scenario, StateCode state)
    {
        var cogsKey = $"{state}_COGS";
        if (scenario.Decisions.TryGetValue(cogsKey, out var decision) &&
            decision.Value is decimal cogs)
        {
            return Math.Max(0, revenue - cogs);
        }

        // Fallback to 70% method if COGS not provided
        return revenue * 0.70m;
    }

    private decimal ComputeMarginLessCompensation(decimal revenue, Scenario scenario, StateCode state)
    {
        var compensationKey = $"{state}_Compensation";
        if (scenario.Decisions.TryGetValue(compensationKey, out var decision) &&
            decision.Value is decimal compensation)
        {
            // Cap at 30% of revenue (Texas rule)
            var cappedCompensation = Math.Min(compensation, revenue * 0.30m);
            return Math.Max(0, revenue - cappedCompensation);
        }

        // Fallback to 70% method if compensation not provided
        return revenue * 0.70m;
    }

    private decimal ComputeCredits(
        decimal stateTax,
        StateRuleSet stateRules,
        Scenario scenario,
        StateCode state)
    {
        decimal totalCredits = 0;

        foreach (var credit in stateRules.AvailableCredits)
        {
            var decisionKey = $"{state}_Credit_{credit.Code}";
            if (scenario.Decisions.TryGetValue(decisionKey, out var decision))
            {
                if (decision.Value is decimal creditAmount)
                {
                    totalCredits += creditAmount;
                    _logger.LogDebug(
                        "Applied credit {Code} in {State}: {Amount:C}",
                        credit.Code,
                        state,
                        creditAmount);
                }
            }
        }

        // Credits cannot exceed tax liability (unless refundable)
        return Math.Min(totalCredits, stateTax);
    }

    private List<TaxCalculationStep> BuildAuditTrail(
        StateFactor stateFactor,
        StateRuleSet stateRules,
        ApportionmentResult apportionmentResult,
        decimal taxableIncome,
        decimal apportionedIncome,
        decimal taxBeforeCredits,
        decimal credits,
        decimal netTax,
        Scenario scenario)
    {
        var trail = new List<TaxCalculationStep>();

        // Step 1: Nexus determination
        trail.Add(new TaxCalculationStep
        {
            StepName = "Nexus Determination",
            Description = $"Nexus type: {stateFactor.NexusType}. Revenue: {stateFactor.Revenue:C}, Property: {stateFactor.Property:C}, Payroll: {stateFactor.Payroll:C}",
            Formula = $"Revenue >= {stateRules.NexusThreshold:C}",
            RuleReference = "Economic Nexus Threshold"
        });

        // Step 2: Starting taxable income
        trail.Add(new TaxCalculationStep
        {
            StepName = "Federal Taxable Income",
            Description = "Starting point for state tax calculation",
            Amount = taxableIncome,
            Formula = "Federal taxable income (pre-state adjustments)"
        });

        // Step 3: Apportionment
        trail.Add(new TaxCalculationStep
        {
            StepName = "Apportionment",
            Description = $"{apportionmentResult.Method}: {apportionmentResult.Calculation}",
            Amount = apportionmentResult.Factor,
            Formula = apportionmentResult.Components != null ? string.Join("; ", apportionmentResult.Components) : ""
        });

        // Step 4: Apportioned income
        trail.Add(new TaxCalculationStep
        {
            StepName = "Apportioned Income",
            Description = "Taxable income allocated to this state",
            Amount = apportionedIncome,
            Formula = $"{taxableIncome:C} × {apportionmentResult.Factor:P4} = {apportionedIncome:C}"
        });

        // Step 5: Tax calculation
        trail.Add(new TaxCalculationStep
        {
            StepName = "Tax Before Credits",
            Description = $"Income tax at {stateRules.TaxRate:P2} rate",
            Amount = taxBeforeCredits,
            Formula = $"{apportionedIncome:C} × {stateRules.TaxRate:P2} = {taxBeforeCredits:C}"
        });

        // Step 6: Credits
        if (credits > 0)
        {
            foreach (var credit in stateRules.AvailableCredits)
            {
                var decisionKey = $"{stateFactor.State}_Credit_{credit.Code}";
                if (scenario.Decisions.TryGetValue(decisionKey, out var decision) &&
                    decision.Value is decimal creditAmount &&
                    creditAmount > 0)
                {
                    trail.Add(new TaxCalculationStep
                    {
                        StepName = $"Credit: {credit.Name}",
                        Description = credit.Description,
                        Amount = -creditAmount,
                        Formula = $"Credit applied: ({creditAmount:C})",
                        RuleReference = credit.Code
                    });
                }
            }
        }

        // Step 7: Net tax
        trail.Add(new TaxCalculationStep
        {
            StepName = "Net Tax Liability",
            Description = $"Final tax after credits (minimum tax: {stateRules.MinimumTax:C})",
            Amount = netTax,
            Formula = $"{taxBeforeCredits:C} - {credits:C} = {netTax:C}",
            RuleReference = "State Tax Code"
        });

        // Step 8: Effective rate
        var effectiveRate = apportionedIncome > 0 ? netTax / apportionedIncome : 0;
        trail.Add(new TaxCalculationStep
        {
            StepName = "Effective Tax Rate",
            Description = "Net tax as percentage of apportioned income",
            Amount = effectiveRate,
            Formula = $"{netTax:C} / {apportionedIncome:C} = {effectiveRate:P4}"
        });

        return trail;
    }
}
