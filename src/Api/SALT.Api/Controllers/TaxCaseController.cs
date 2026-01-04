using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SALT.Domain;
using SALT.Persistence;

namespace SALT.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TaxCaseController : ControllerBase
{
    private readonly SaltDbContext _context;
    private readonly ILogger<TaxCaseController> _logger;

    public TaxCaseController(SaltDbContext context, ILogger<TaxCaseController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get all tax cases
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaxCase>>> GetTaxCases()
    {
        var cases = await _context.TaxCases
            .Include(tc => tc.EntityGroup)
            .Include(tc => tc.StateFactors)
            .Include(tc => tc.Scenarios)
            .ToListAsync();

        return Ok(cases);
    }

    /// <summary>
    /// Get a specific tax case by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<TaxCase>> GetTaxCase(Guid id)
    {
        var taxCase = await _context.TaxCases
            .Include(tc => tc.EntityGroup)
                .ThenInclude(eg => eg.Members)
            .Include(tc => tc.StateFactors)
            .Include(tc => tc.Scenarios)
            .FirstOrDefaultAsync(tc => tc.Id == id);

        if (taxCase == null)
        {
            return NotFound(new { message = $"Tax case with ID {id} not found" });
        }

        return Ok(taxCase);
    }

    /// <summary>
    /// Create a new tax case
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<TaxCase>> CreateTaxCase(CreateTaxCaseRequest request)
    {
        var taxCase = new TaxCase
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            EntityGroup = request.EntityGroup,
            TaxYear = request.TaxYear,
            RuleSetVersionId = request.RuleSetVersionId,
            StateFactors = request.StateFactors ?? new List<StateFactor>(),
            Status = CaseStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        _context.TaxCases.Add(taxCase);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created tax case {TaxCaseId} - {Name}", taxCase.Id, taxCase.Name);

        return CreatedAtAction(nameof(GetTaxCase), new { id = taxCase.Id }, taxCase);
    }

    /// <summary>
    /// Update an existing tax case
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTaxCase(Guid id, UpdateTaxCaseRequest request)
    {
        var taxCase = await _context.TaxCases.FindAsync(id);
        if (taxCase == null)
        {
            return NotFound(new { message = $"Tax case with ID {id} not found" });
        }

        taxCase.Name = request.Name;
        taxCase.Status = request.Status;
        taxCase.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated tax case {TaxCaseId}", id);

        return NoContent();
    }

    /// <summary>
    /// Delete a tax case
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTaxCase(Guid id)
    {
        var taxCase = await _context.TaxCases.FindAsync(id);
        if (taxCase == null)
        {
            return NotFound(new { message = $"Tax case with ID {id} not found" });
        }

        _context.TaxCases.Remove(taxCase);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted tax case {TaxCaseId}", id);

        return NoContent();
    }

    /// <summary>
    /// Get scenarios for a specific tax case
    /// </summary>
    [HttpGet("{id}/scenarios")]
    public async Task<ActionResult<IEnumerable<Scenario>>> GetScenarios(Guid id)
    {
        var taxCase = await _context.TaxCases.FindAsync(id);
        if (taxCase == null)
        {
            return NotFound(new { message = $"Tax case with ID {id} not found" });
        }

        var scenarios = await _context.Scenarios
            .Where(s => s.TaxCaseId == id)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        return Ok(scenarios);
    }

    /// <summary>
    /// Get a specific scenario
    /// </summary>
    [HttpGet("{taxCaseId}/scenarios/{scenarioId}")]
    public async Task<ActionResult<Scenario>> GetScenario(Guid taxCaseId, Guid scenarioId)
    {
        var scenario = await _context.Scenarios
            .FirstOrDefaultAsync(s => s.Id == scenarioId && s.TaxCaseId == taxCaseId);

        if (scenario == null)
        {
            return NotFound(new { message = $"Scenario with ID {scenarioId} not found" });
        }

        return Ok(scenario);
    }
}

// Request DTOs
public record CreateTaxCaseRequest(
    string Name,
    EntityGroup EntityGroup,
    TaxYear TaxYear,
    Guid RuleSetVersionId,
    List<StateFactor>? StateFactors
);

public record UpdateTaxCaseRequest(
    string Name,
    CaseStatus Status
);
