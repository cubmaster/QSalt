namespace SALT.Domain;

/// <summary>
/// Represents a group of related legal entities (company/subsidiaries) for tax purposes
/// </summary>
public class EntityGroup
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public EntityType Type { get; set; }
    public decimal FederalTaxableIncome { get; set; }

    public ICollection<Entity> Members { get; set; } = new List<Entity>();
}

/// <summary>
/// Individual legal entity within an entity group
/// </summary>
public class Entity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? EIN { get; set; } // Employer Identification Number
    public string? StateOfIncorporation { get; set; }
    public EntityType Type { get; set; }
}

/// <summary>
/// Type of business entity for tax purposes
/// </summary>
public enum EntityType
{
    CCorporation,
    SCorporation,
    Partnership,
    LLC,
    SoleProprietorship
}
