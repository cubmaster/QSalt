using Microsoft.Extensions.Logging;
using SALT.Domain;
using SALT.Optimization.Compiler;
using SALT.Optimization.Quantum;
using SALT.TaxEngine;

namespace SALT.Optimization.Orchestrator;

/// <summary>
/// Orchestrates the quantum-in-the-loop optimization process
/// </summary>
public class OptimizationOrchestrator : IOptimizationOrchestrator
{
    private readonly IOptimizationProblemCompiler _problemCompiler;
    private readonly IQuantumSolverService _quantumSolver;
    private readonly ITaxCalculationService _taxCalculationService;
    private readonly IExplainabilityEventPublisher _eventPublisher;
    private readonly ILogger<OptimizationOrchestrator> _logger;

    public OptimizationOrchestrator(
        IOptimizationProblemCompiler problemCompiler,
        IQuantumSolverService quantumSolver,
        ITaxCalculationService taxCalculationService,
        IExplainabilityEventPublisher eventPublisher,
        ILogger<OptimizationOrchestrator> logger)
    {
        _problemCompiler = problemCompiler;
        _quantumSolver = quantumSolver;
        _taxCalculationService = taxCalculationService;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<OptimizationRunResult> OptimizeAsync(
        TaxCase taxCase,
        OptimizationSettings settings,
        CancellationToken cancellationToken = default)
    {
        var runId = Guid.NewGuid();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        _logger.LogInformation(
            "Starting optimization run {RunId} for tax case {TaxCaseId}",
            runId,
            taxCase.Id);

        // Step 1: Compute baseline tax (no optimizations)
        await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
        {
            Type = EventType.BaselineComputationStarted,
            Message = "Computing baseline tax with no optimizations...",
            Timestamp = DateTime.UtcNow
        });

        var baselineScenario = CreateBaselineScenario(taxCase);
        var baselineResult = await _taxCalculationService.ComputeScenarioAsync(
            taxCase,
            baselineScenario,
            cancellationToken);

        var baselineTax = baselineResult.TotalTax;

        await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
        {
            Type = EventType.BaselineComputed,
            Message = $"Baseline tax computed: {baselineTax:C}",
            Data = new { BaselineTax = baselineTax },
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("Baseline tax: {BaselineTax:C}", baselineTax);

        // Step 2: Compile optimization problem
        await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
        {
            Type = EventType.ProblemCompilationStarted,
            Message = "Compiling tax optimization problem for quantum solving...",
            Timestamp = DateTime.UtcNow
        });

        var problem = await _problemCompiler.CompileAsync(taxCase, baselineTax, cancellationToken);

        await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
        {
            Type = EventType.QuantumProblemCompiled,
            Message = $"Problem compiled: {problem.QubitCount} qubits, {problem.SearchSpaceSize:N0} search space",
            Data = new
            {
                problem.QubitCount,
                problem.SearchSpaceSize,
                VariableCount = problem.Variables.Count,
                ConstraintCount = problem.Constraints.Count,
                Variables = problem.Variables.Select(v => new
                {
                    v.Name,
                    v.Type,
                    v.QubitCount,
                    v.PossibleValues
                })
            },
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation(
            "Problem compiled: {QubitCount} qubits, {VariableCount} variables",
            problem.QubitCount,
            problem.Variables.Count);

        // Step 3: Iterative quantum-in-the-loop optimization
        var bestScenario = baselineScenario;
        var bestTax = baselineTax;
        var allScenarios = new List<Scenario> { baselineScenario };

        for (int iteration = 1; iteration <= settings.MaxIterations; iteration++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            _logger.LogInformation("Starting iteration {Iteration}", iteration);

            await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
            {
                Type = EventType.QuantumIterationStarted,
                Message = $"Iteration {iteration}: Invoking quantum solver...",
                Data = new { Iteration = iteration },
                Timestamp = DateTime.UtcNow
            });

            // Step 3a: Invoke Q# quantum solver (MANDATORY)
            await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
            {
                Type = EventType.QuantumSolverInvoked,
                Message = $"Running {settings.Algorithm} algorithm with {problem.QubitCount} qubits...",
                Data = new
                {
                    Algorithm = settings.Algorithm.ToString(),
                    problem.QubitCount,
                    problem.SearchSpaceSize
                },
                Timestamp = DateTime.UtcNow
            });

            var quantumResult = await _quantumSolver.SolveAsync(
                problem,
                new QuantumSolverOptions
                {
                    Algorithm = settings.Algorithm,
                    NumShots = settings.NumShots,
                    MaxCandidates = settings.MaxCandidatesPerIteration,
                    QAOALayers = settings.QAOALayers
                },
                cancellationToken);

            await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
            {
                Type = EventType.QuantumCandidatesReturned,
                Message = $"Quantum solver returned {quantumResult.CandidateBitstrings.Count} candidates in {quantumResult.ExecutionTimeMs}ms",
                Data = new
                {
                    CandidateCount = quantumResult.CandidateBitstrings.Count,
                    quantumResult.ExecutionTimeMs,
                    Candidates = quantumResult.CandidateBitstrings.Take(5).ToList() // Sample
                },
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation(
                "Quantum solver returned {CandidateCount} candidates",
                quantumResult.CandidateBitstrings.Count);

            // Step 3b: Decode bitstrings to scenarios
            var candidateScenarios = DecodeBitstringsToScenarios(
                quantumResult.CandidateBitstrings,
                problem,
                taxCase);

            // Step 3c: Evaluate each candidate classically (full tax calculation)
            decimal iterationBestTax = bestTax;
            Scenario? iterationBestScenario = null;

            foreach (var candidate in candidateScenarios)
            {
                var scenarioResult = await _taxCalculationService.ComputeScenarioAsync(
                    taxCase,
                    candidate,
                    cancellationToken);

                candidate.Metadata.TotalTax = scenarioResult.TotalTax;
                candidate.Metadata.Savings = baselineTax - scenarioResult.TotalTax;
                candidate.Metadata.EffectiveRate = scenarioResult.EffectiveRate;

                allScenarios.Add(candidate);

                await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
                {
                    Type = EventType.ScenarioEvaluated,
                    Message = $"Evaluated scenario: {scenarioResult.TotalTax:C} (savings: {candidate.Metadata.Savings:C})",
                    Data = new
                    {
                        ScenarioName = candidate.Name,
                        TotalTax = scenarioResult.TotalTax,
                        Savings = candidate.Metadata.Savings,
                        scenarioResult.EffectiveRate,
                        Decisions = candidate.Decisions.Select(d => new { d.Key, d.Value.Value })
                    },
                    Timestamp = DateTime.UtcNow
                });

                if (scenarioResult.TotalTax < iterationBestTax)
                {
                    iterationBestTax = scenarioResult.TotalTax;
                    iterationBestScenario = candidate;
                }

                if (scenarioResult.TotalTax < bestTax)
                {
                    bestTax = scenarioResult.TotalTax;
                    bestScenario = candidate;

                    _logger.LogInformation(
                        "New best scenario found: {TotalTax:C} (savings: {Savings:C})",
                        bestTax,
                        baselineTax - bestTax);
                }
            }

            // Step 3d: Check convergence
            var improvement = iterationBestScenario != null
                ? (bestTax - iterationBestTax) / baselineTax
                : 0;

            await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
            {
                Type = EventType.IterationCompleted,
                Message = $"Iteration {iteration} complete. Best this iteration: {iterationBestTax:C}",
                Data = new
                {
                    Iteration = iteration,
                    IterationBestTax = iterationBestTax,
                    OverallBestTax = bestTax,
                    ImprovementPercent = improvement * 100
                },
                Timestamp = DateTime.UtcNow
            });

            if (Math.Abs(improvement) < (decimal)settings.ConvergenceThreshold)
            {
                _logger.LogInformation(
                    "Convergence achieved at iteration {Iteration} (improvement: {Improvement:P})",
                    iteration,
                    improvement);

                await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
                {
                    Type = EventType.ConvergenceAchieved,
                    Message = $"Optimization converged after {iteration} iterations",
                    Data = new { Iteration = iteration, ImprovementPercent = improvement * 100 },
                    Timestamp = DateTime.UtcNow
                });

                break;
            }
        }

        stopwatch.Stop();

        // Final result
        var totalSavings = baselineTax - bestTax;
        var savingsPercent = totalSavings / baselineTax;

        await _eventPublisher.PublishAsync(runId, new ExplainabilityEvent
        {
            Type = EventType.OptimizationCompleted,
            Message = $"Optimization complete! Best tax: {bestTax:C}, Savings: {totalSavings:C} ({savingsPercent:P})",
            Data = new
            {
                BaselineTax = baselineTax,
                OptimizedTax = bestTax,
                TotalSavings = totalSavings,
                SavingsPercent = savingsPercent,
                TotalTimeMs = stopwatch.ElapsedMilliseconds,
                ScenariosEvaluated = allScenarios.Count
            },
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation(
            "Optimization completed in {ElapsedMs}ms. Best tax: {BestTax:C}, Savings: {Savings:C}",
            stopwatch.ElapsedMilliseconds,
            bestTax,
            totalSavings);

        return new OptimizationRunResult
        {
            RunId = runId,
            TaxCaseId = taxCase.Id,
            BaselineTax = baselineTax,
            OptimizedTax = bestTax,
            TotalSavings = totalSavings,
            SavingsPercent = savingsPercent,
            BestScenario = bestScenario,
            AllScenarios = allScenarios.OrderBy(s => s.Metadata.TotalTax).ToList(),
            ExecutionTimeMs = stopwatch.ElapsedMilliseconds,
            IterationsCompleted = allScenarios.Count / settings.MaxCandidatesPerIteration
        };
    }

    private Scenario CreateBaselineScenario(TaxCase taxCase)
    {
        return new Scenario
        {
            Id = Guid.NewGuid(),
            TaxCaseId = taxCase.Id,
            Name = "Baseline (No Optimizations)",
            Decisions = new Dictionary<string, DecisionVariable>(),
            Metadata = new ScenarioMetadata
            {
                IsBaseline = true,
                CreatedAt = DateTime.UtcNow
            }
        };
    }

    private List<Scenario> DecodeBitstringsToScenarios(
        List<string> bitstrings,
        OptimizationProblem problem,
        TaxCase taxCase)
    {
        var scenarios = new List<Scenario>();

        foreach (var bitstring in bitstrings)
        {
            var scenario = new Scenario
            {
                Id = Guid.NewGuid(),
                TaxCaseId = taxCase.Id,
                Name = $"Quantum Candidate {scenarios.Count + 1}",
                Decisions = new Dictionary<string, DecisionVariable>(),
                Metadata = new ScenarioMetadata
                {
                    QuantumBitstring = bitstring,
                    CreatedAt = DateTime.UtcNow
                }
            };

            // Decode each variable from bitstring
            foreach (var variable in problem.Variables)
            {
                var value = DecodeVariableValue(variable, bitstring);

                scenario.Decisions[variable.Name] = new DecisionVariable
                {
                    Name = variable.Name,
                    Type = variable.Type == QuantumVariableType.Boolean
                        ? DecisionType.Boolean
                        : DecisionType.Enumeration,
                    Value = value,
                    QubitIndex = variable.QubitStartIndex,
                    LegalBasis = variable.LegalBasis
                };
            }

            scenarios.Add(scenario);
        }

        return scenarios;
    }

    private object DecodeVariableValue(QuantumVariable variable, string bitstring)
    {
        if (variable.QubitStartIndex >= bitstring.Length)
            return false; // Default

        if (variable.Type == QuantumVariableType.Boolean)
        {
            // Single qubit
            return bitstring[variable.QubitStartIndex] == '1';
        }
        else
        {
            // Multi-qubit enumeration
            var bits = bitstring.Substring(variable.QubitStartIndex, variable.QubitCount);
            var index = Convert.ToInt32(bits, 2);

            if (index < variable.PossibleValues.Count)
            {
                return variable.PossibleValues[index];
            }

            return variable.PossibleValues[0]; // Default to first value
        }
    }
}

/// <summary>
/// Settings for optimization run
/// </summary>
public class OptimizationSettings
{
    public int MaxIterations { get; set; } = 5;
    public int MaxCandidatesPerIteration { get; set; } = 20;
    public int NumShots { get; set; } = 100;
    public double ConvergenceThreshold { get; set; } = 0.01; // 1% improvement
    public QuantumAlgorithm Algorithm { get; set; } = QuantumAlgorithm.Grover;
    public int QAOALayers { get; set; } = 3;
}

/// <summary>
/// Result of an optimization run
/// </summary>
public class OptimizationRunResult
{
    public Guid RunId { get; set; }
    public Guid TaxCaseId { get; set; }
    public decimal BaselineTax { get; set; }
    public decimal OptimizedTax { get; set; }
    public decimal TotalSavings { get; set; }
    public decimal SavingsPercent { get; set; }
    public Scenario BestScenario { get; set; } = null!;
    public List<Scenario> AllScenarios { get; set; } = new();
    public long ExecutionTimeMs { get; set; }
    public int IterationsCompleted { get; set; }
}

public interface IOptimizationOrchestrator
{
    Task<OptimizationRunResult> OptimizeAsync(
        TaxCase taxCase,
        OptimizationSettings settings,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Publishes explainability events for real-time streaming
/// </summary>
public interface IExplainabilityEventPublisher
{
    Task PublishAsync(Guid runId, ExplainabilityEvent evt);
}

/// <summary>
/// Explainability event for SSE streaming
/// </summary>
public class ExplainabilityEvent
{
    public EventType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
    public DateTime Timestamp { get; set; }
}

public enum EventType
{
    BaselineComputationStarted,
    BaselineComputed,
    ProblemCompilationStarted,
    QuantumProblemCompiled,
    QuantumIterationStarted,
    QuantumSolverInvoked,
    QuantumCandidatesReturned,
    ScenarioEvaluated,
    IterationCompleted,
    ConvergenceAchieved,
    OptimizationCompleted
}
