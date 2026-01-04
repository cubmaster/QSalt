using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SALT.TaxEngine;

public static class Extensions
{
    /// <summary>
    /// Adds the SALT Tax Engine services to the dependency injection container
    /// </summary>
    public static IServiceCollection AddTaxEngine(
        this IServiceCollection services,
        string? stateRulesPath = null)
    {
        // Use provided path or default to embedded rules
        var rulesPath = stateRulesPath ?? GetDefaultRulesPath();

        // Register tax engine services
        services.AddScoped<IApportionmentService, ApportionmentService>();
        services.AddScoped<ITaxCalculationService, TaxCalculationService>();

        // Register rule provider with configured path
        services.AddSingleton<IJurisdictionRuleProvider>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<JsonJurisdictionRuleProvider>>();
            return new JsonJurisdictionRuleProvider(rulesPath, logger);
        });

        return services;
    }

    private static string GetDefaultRulesPath()
    {
        // Default to the Jurisdictions.States directory in the solution
        var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;

        // Navigate up to find the source directory
        var directory = new DirectoryInfo(baseDirectory);
        while (directory != null && !directory.Name.Equals("bin", StringComparison.OrdinalIgnoreCase))
        {
            directory = directory.Parent;
        }

        if (directory?.Parent != null)
        {
            // We're now in the project directory
            var projectRoot = directory.Parent.Parent?.Parent?.Parent; // Go up to src
            if (projectRoot != null)
            {
                var rulesPath = Path.Combine(
                    projectRoot.FullName,
                    "Tax",
                    "SALT.Jurisdictions.States");

                if (Directory.Exists(rulesPath))
                {
                    return rulesPath;
                }
            }
        }

        // Fallback to current directory
        return Path.Combine(Directory.GetCurrentDirectory(), "StateRules");
    }
}
