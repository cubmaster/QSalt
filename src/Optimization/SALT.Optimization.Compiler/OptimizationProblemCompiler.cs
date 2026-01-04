using SALT.Domain;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace SALT.Optimization.Compiler;

/// <summary>
/// Compiles a tax optimization problem into a quantum-solvable format
/// </summary>
public class OptimizationProblemCompiler : IOptimizationProblemCompiler
{
    private readonly ILogger<OptimizationProblemCompiler> _logger;

    public OptimizationProblemCompiler(ILogger<OptimizationProblemCompiler> logger)
    {
        _logger = logger;
    }

    public async Task<OptimizationProblem> CompileAsync(
        TaxCase taxCase,
        decimal baselineTax,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Compiling optimization problem for tax case {TaxCaseId}",
            taxCase.Id);

        var problem = new OptimizationProblem
        {
            TaxCaseId = taxCase.Id
        };

        // Identify decision variables based on state factors and rules
        await IdentifyDecisionVariablesAsync(problem, taxCase, cancellationToken);

        // Build constraints based on tax law
        BuildConstraints(problem, taxCase);

        // Build objective function (minimize total tax)
        BuildObjectiveFunction(problem, taxCase);

        // Calculate metadata
        problem.Metadata = new CompilationMetadata
        {
            EstimatedBaselineTax = baselineTax,
            StatesWithNexus = taxCase.StateFactors.Count(sf => sf.HasNexus),
            CompilationTimeMs = stopwatch.ElapsedMilliseconds,
            Notes = $"Compiled for {taxCase.StateFactors.Count} states with {problem.Variables.Count} decision variables"
        };

        problem.QubitCount = problem.Variables.Sum(v => v.QubitCount);
        problem.SearchSpaceSize = (long)Math.Pow(2, problem.QubitCount);

        _logger.LogInformation(
            "Optimization problem compiled: {QubitCount} qubits, {SearchSpaceSize} search space, {VariableCount} variables",
            problem.QubitCount,
            problem.SearchSpaceSize,
            problem.Variables.Count);

        return problem;
    }

    private async Task IdentifyDecisionVariablesAsync(
        OptimizationProblem problem,
        TaxCase taxCase,
        CancellationToken cancellationToken)
    {
        int qubitIndex = 0;

        // For each state with nexus, identify possible elections
        foreach (var stateFactor in taxCase.StateFactors.Where(sf => sf.HasNexus))
        {
            // Throwback election (applicable in some states)
            if (StateSupportsThrowback(stateFactor.State))
            {
                problem.Variables.Add(new QuantumVariable
                {
                    Name = $"{stateFactor.State}_ThrowbackElection",
                    Description = $"{stateFactor.State} throwback rule election",
                    State = stateFactor.State,
                    Type = QuantumVariableType.Boolean,
                    QubitStartIndex = qubitIndex++,
                    QubitCount = 1,
                    PossibleValues = new List<string> { "No", "Yes" },
                    LegalBasis = "State throwback/throwout rules"
                });
            }

            // Market-based sourcing election (where optional)
            if (StateHasOptionalMarketSourcing(stateFactor.State))
            {
                problem.Variables.Add(new QuantumVariable
                {
                    Name = $"{stateFactor.State}_MarketSourcingElection",
                    Description = $"{stateFactor.State} market-based sourcing election",
                    State = stateFactor.State,
                    Type = QuantumVariableType.Boolean,
                    QubitStartIndex = qubitIndex++,
                    QubitCount = 1,
                    PossibleValues = new List<string> { "CostOfPerformance", "MarketBased" },
                    LegalBasis = "State sourcing rules"
                });
            }

            // Filing method (separate, combined, consolidated)
            if (StateSupportsMultipleFilingMethods(stateFactor.State))
            {
                // 2 qubits for 3-4 filing methods
                problem.Variables.Add(new QuantumVariable
                {
                    Name = $"{stateFactor.State}_FilingMethod",
                    Description = $"{stateFactor.State} filing method election",
                    State = stateFactor.State,
                    Type = QuantumVariableType.Enumeration,
                    QubitStartIndex = qubitIndex,
                    QubitCount = 2,
                    PossibleValues = new List<string> { "Separate", "Combined", "Consolidated", "Unitary" },
                    LegalBasis = "State combined reporting rules"
                });
                qubitIndex += 2;
            }
        }

        // Add cross-state optimization variables
        // Example: Shift income between states (where legal)
        if (taxCase.StateFactors.Count > 1)
        {
            problem.Variables.Add(new QuantumVariable
            {
                Name = "IntercompanyPricingStrategy",
                Description = "Transfer pricing optimization strategy",
                State = null, // Applies across all states
                Type = QuantumVariableType.Enumeration,
                QubitStartIndex = qubitIndex,
                QubitCount = 2,
                PossibleValues = new List<string> { "Conservative", "Moderate", "Aggressive", "Custom" },
                LegalBasis = "IRC Section 482"
            });
            qubitIndex += 2;
        }

        await Task.CompletedTask;
    }

    private void BuildConstraints(OptimizationProblem problem, TaxCase taxCase)
    {
        // Constraint 1: Can't elect throwback in states that don't allow it
        foreach (var variable in problem.Variables.Where(v => v.Name.Contains("ThrowbackElection")))
        {
            if (!StateAllowsThrowback(variable.State!.Value))
            {
                problem.Constraints.Add(new Constraint
                {
                    Id = $"NoThrowback_{variable.State}",
                    Type = ConstraintType.Hard,
                    InvolvedVariables = new List<string> { variable.Name },
                    Expression = $"{variable.Name} = 0",
                    PenaltyWeight = 10000.0
                });
            }
        }

        // Constraint 2: Combined filing requires multiple entities
        foreach (var variable in problem.Variables.Where(v => v.Name.Contains("FilingMethod")))
        {
            if (taxCase.EntityGroup.Members.Count <= 1)
            {
                problem.Constraints.Add(new Constraint
                {
                    Id = $"SingleEntityFiling_{variable.State}",
                    Type = ConstraintType.Hard,
                    InvolvedVariables = new List<string> { variable.Name },
                    Expression = $"{variable.Name} = 0 (Separate filing only)",
                    PenaltyWeight = 10000.0
                });
            }
        }

        // Constraint 3: Intercompany pricing must be consistent across states
        var pricingVars = problem.Variables.Where(v => v.Name.Contains("IntercompanyPricing")).ToList();
        if (pricingVars.Count > 0)
        {
            problem.Constraints.Add(new Constraint
            {
                Id = "ConsistentTransferPricing",
                Type = ConstraintType.Soft,
                InvolvedVariables = pricingVars.Select(v => v.Name).ToList(),
                Expression = "All intercompany pricing decisions must be consistent",
                PenaltyWeight = 5000.0
            });
        }
    }

    private void BuildObjectiveFunction(OptimizationProblem problem, TaxCase taxCase)
    {
        // The objective is to minimize total tax liability
        // For quantum circuits, we need a simplified proxy function
        // In reality, the full tax calculation happens classically after quantum sampling

        // Linear terms: each variable has an estimated impact on tax
        for (int i = 0; i < problem.Variables.Count; i++)
        {
            var variable = problem.Variables[i];

            // Estimate tax impact (this is a simplified heuristic)
            double estimatedImpact = EstimateVariableImpact(variable, taxCase);

            if (Math.Abs(estimatedImpact) > 0.01)
            {
                problem.Objective.LinearCoefficients[i] = estimatedImpact;
            }
        }

        // Quadratic terms: interactions between variables
        // For now, keep it simple - can be enhanced later
        // Example: throwback + market sourcing interaction

        problem.Objective.Expression = BuildObjectiveExpression(problem);
    }

    private double EstimateVariableImpact(QuantumVariable variable, TaxCase taxCase)
    {
        // Simplified heuristic for variable impact on tax
        // Positive values increase tax, negative values decrease tax

        if (variable.Name.Contains("ThrowbackElection"))
        {
            // Throwback typically increases tax (assigns more sales to the state)
            return 1000.0; // Placeholder
        }

        if (variable.Name.Contains("MarketSourcing"))
        {
            // Market-based sourcing impact depends on state
            return -500.0; // Placeholder
        }

        if (variable.Name.Contains("FilingMethod"))
        {
            // Combined filing can reduce tax through loss sharing
            return -2000.0; // Placeholder
        }

        if (variable.Name.Contains("IntercompanyPricing"))
        {
            // Transfer pricing can significantly impact tax
            return -5000.0; // Placeholder
        }

        return 0.0;
    }

    private string BuildObjectiveExpression(OptimizationProblem problem)
    {
        var terms = new List<string>();

        foreach (var (index, coeff) in problem.Objective.LinearCoefficients)
        {
            var variable = problem.Variables[index];
            terms.Add($"{coeff:F2} * {variable.Name}");
        }

        return string.Join(" + ", terms);
    }

    // Helper methods for state-specific logic
    private bool StateSupportsThrowback(StateCode state)
    {
        // States with throwback rules
        return state switch
        {
            StateCode.IL => true,
            StateCode.MS => true,
            StateCode.PA => true,
            _ => false
        };
    }

    private bool StateAllowsThrowback(StateCode state)
    {
        return StateSupportsThrowback(state);
    }

    private bool StateHasOptionalMarketSourcing(StateCode state)
    {
        // Most states have mandatory market-based sourcing now
        // Return false for simplicity
        return false;
    }

    private bool StateSupportsMultipleFilingMethods(StateCode state)
    {
        // States with combined/consolidated reporting options
        return state switch
        {
            StateCode.CA => true, // Combined reporting required
            StateCode.NY => true, // Optional combined filing
            StateCode.IL => true,
            _ => false
        };
    }
}
