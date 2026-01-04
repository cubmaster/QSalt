using Microsoft.AspNetCore.Mvc;
using SALT.Domain;
using SALT.TaxEngine;
using SALT.Optimization.Orchestrator;
using SALT.Optimization.Quantum;

namespace SALT.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OptimizationController : ControllerBase
{
    private readonly ITaxCalculationService _taxCalculationService;
    private readonly IOptimizationOrchestrator _optimizationOrchestrator;
    private readonly ILogger<OptimizationController> _logger;

    public OptimizationController(
        ITaxCalculationService taxCalculationService,
        IOptimizationOrchestrator optimizationOrchestrator,
        ILogger<OptimizationController> logger)
    {
        _taxCalculationService = taxCalculationService;
        _optimizationOrchestrator = optimizationOrchestrator;
        _logger = logger;
    }

    /// <summary>
    /// Compute baseline tax for a tax case
    /// </summary>
    [HttpPost("baseline")]
    public async Task<ActionResult<ScenarioResult>> ComputeBaseline(BaselineTaxRequest request)
    {
        _logger.LogInformation("Computing baseline tax for case: {CaseName}", request.CaseName);

        // Create a tax case from the request
        var taxCase = new TaxCase
        {
            Id = Guid.NewGuid(),
            Name = request.CaseName,
            EntityGroup = new EntityGroup
            {
                Id = Guid.NewGuid(),
                Name = request.EntityName,
                Type = EntityType.CCorporation,
                FederalTaxableIncome = request.FederalTaxableIncome
            },
            TaxYear = new TaxYear
            {
                Year = request.TaxYear,
                Start = new DateOnly(request.TaxYear, 1, 1),
                End = new DateOnly(request.TaxYear, 12, 31),
                IsShortYear = false
            },
            RuleSetVersionId = Guid.Empty, // Default rule set
            StateFactors = request.StateFactors.Select(sf => new StateFactor
            {
                Id = Guid.NewGuid(),
                State = sf.State,
                Revenue = sf.Revenue,
                Property = sf.Property,
                Payroll = sf.Payroll,
                HasNexus = sf.Revenue > 0 || sf.Property > 0 || sf.Payroll > 0,
                NexusType = NexusType.Both
            }).ToList()
        };

        // Compute baseline tax
        var result = await _taxCalculationService.ComputeBaselineAsync(taxCase);

        return Ok(result);
    }

    /// <summary>
    /// Run quantum optimization to find tax-minimizing scenarios
    /// </summary>
    [HttpPost("optimize")]
    public async Task<ActionResult<OptimizationRunResult>> Optimize(OptimizeRequest request)
    {
        _logger.LogInformation("Starting optimization for case: {CaseName}", request.CaseName);

        // Create a tax case from the request
        var taxCase = new TaxCase
        {
            Id = Guid.NewGuid(),
            Name = request.CaseName,
            EntityGroup = new EntityGroup
            {
                Id = Guid.NewGuid(),
                Name = request.EntityName,
                Type = EntityType.CCorporation,
                FederalTaxableIncome = request.FederalTaxableIncome
            },
            TaxYear = new TaxYear
            {
                Year = request.TaxYear,
                Start = new DateOnly(request.TaxYear, 1, 1),
                End = new DateOnly(request.TaxYear, 12, 31),
                IsShortYear = false
            },
            RuleSetVersionId = Guid.Empty, // Default rule set
            StateFactors = request.StateFactors.Select(sf => new StateFactor
            {
                Id = Guid.NewGuid(),
                State = sf.State,
                Revenue = sf.Revenue,
                Property = sf.Property,
                Payroll = sf.Payroll,
                HasNexus = sf.Revenue > 0 || sf.Property > 0 || sf.Payroll > 0,
                NexusType = NexusType.Both
            }).ToList()
        };

        // Run quantum optimization
        var settings = new OptimizationSettings
        {
            MaxIterations = request.MaxIterations ?? 5,
            MaxCandidatesPerIteration = request.MaxCandidatesPerIteration ?? 20,
            NumShots = request.NumShots ?? 100,
            Algorithm = request.Algorithm ?? QuantumAlgorithm.Grover,
            QAOALayers = request.QAOALayers ?? 3
        };

        var result = await _optimizationOrchestrator.OptimizeAsync(taxCase, settings);

        return Ok(result);
    }
}

// Request DTOs
public record BaselineTaxRequest(
    string CaseName,
    string EntityName,
    int TaxYear,
    decimal FederalTaxableIncome,
    List<StateFactorRequest> StateFactors
);

public record OptimizeRequest(
    string CaseName,
    string EntityName,
    int TaxYear,
    decimal FederalTaxableIncome,
    List<StateFactorRequest> StateFactors,
    int? MaxIterations = null,
    int? MaxCandidatesPerIteration = null,
    int? NumShots = null,
    QuantumAlgorithm? Algorithm = null,
    int? QAOALayers = null
);

public record StateFactorRequest(
    StateCode State,
    decimal Revenue,
    decimal Property,
    decimal Payroll
);
