using Microsoft.EntityFrameworkCore;
using SALT.Domain;

namespace SALT.Persistence;

/// <summary>
/// Database context for the SALT tax optimization system
/// </summary>
public class SaltDbContext : DbContext
{
    public SaltDbContext(DbContextOptions<SaltDbContext> options) : base(options)
    {
    }

    // Main entities
    public DbSet<TaxCase> TaxCases => Set<TaxCase>();
    public DbSet<EntityGroup> EntityGroups => Set<EntityGroup>();
    public DbSet<Entity> Entities => Set<Entity>();
    public DbSet<StateFactor> StateFactors => Set<StateFactor>();
    public DbSet<Scenario> Scenarios => Set<Scenario>();
    public DbSet<RuleSetVersion> RuleSetVersions => Set<RuleSetVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // TaxCase configuration
        modelBuilder.Entity<TaxCase>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Status).HasConversion<string>();

            // Owned entity for TaxYear
            entity.OwnsOne(e => e.TaxYear, taxYear =>
            {
                taxYear.Property(ty => ty.Year).IsRequired();
                taxYear.Property(ty => ty.Start).IsRequired();
                taxYear.Property(ty => ty.End).IsRequired();
            });

            // Relationships
            entity.HasOne(e => e.EntityGroup)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(e => e.StateFactors)
                .WithOne()
                .HasForeignKey(sf => sf.TaxCaseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Scenarios)
                .WithOne()
                .HasForeignKey(s => s.TaxCaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // EntityGroup configuration
        modelBuilder.Entity<EntityGroup>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Type).HasConversion<string>();
            entity.Property(e => e.FederalTaxableIncome).HasColumnType("decimal(18,2)");

            entity.HasMany(e => e.Members)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Entity configuration
        modelBuilder.Entity<Entity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Type).HasConversion<string>();
            entity.Property(e => e.EIN).HasMaxLength(20);
            entity.Property(e => e.StateOfIncorporation).HasMaxLength(2);
        });

        // StateFactor configuration
        modelBuilder.Entity<StateFactor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.State).HasConversion<string>();
            entity.Property(e => e.NexusType).HasConversion<string>();
            entity.Property(e => e.Revenue).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Property).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Payroll).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ThresholdMetric).HasColumnType("decimal(18,2)");

            entity.HasIndex(e => new { e.TaxCaseId, e.State });
        });

        // Scenario configuration
        modelBuilder.Entity<Scenario>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.TotalTax).HasColumnType("decimal(18,2)");

            // Store complex objects as JSON
            entity.Property(e => e.Decisions)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, DecisionVariable>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new()
                );

            entity.Property(e => e.StateResults)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<StateCode, StateResult>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new()
                );

            // Owned entity for Metadata
            entity.OwnsOne(e => e.Metadata, metadata =>
            {
                metadata.Property(m => m.Source).HasMaxLength(100);
            });

            entity.HasIndex(e => e.TaxCaseId);
        });

        // RuleSetVersion configuration
        modelBuilder.Entity<RuleSetVersion>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Version).IsRequired().HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(200);

            // Store state rules as JSON
            entity.Property(e => e.StateRules)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<StateCode, StateRuleSet>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new()
                );

            entity.HasIndex(e => e.Version).IsUnique();
            entity.HasIndex(e => e.EffectiveDate);
        });
    }
}
