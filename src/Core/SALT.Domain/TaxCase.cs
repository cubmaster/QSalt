namespace SALT.Domain;

/// <summary>
/// Represents a multi-state tax optimization case containing entity information,
/// state factors, and scenarios for tax calculation and optimization.
/// </summary>
public class TaxCase
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public EntityGroup EntityGroup { get; set; } = null!;
    public TaxYear TaxYear { get; set; } = null!;
    public Guid RuleSetVersionId { get; set; }

    public ICollection<StateFactor> StateFactors { get; set; } = new List<StateFactor>();
    public ICollection<Scenario> Scenarios { get; set; } = new List<Scenario>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public CaseStatus Status { get; set; } = CaseStatus.Draft;
}

/// <summary>
/// Status of a tax case in the system
/// </summary>
public enum CaseStatus
{
    Draft,
    InProgress,
    OptimizationComplete,
    UnderReview,
    Approved,
    Filed
}
