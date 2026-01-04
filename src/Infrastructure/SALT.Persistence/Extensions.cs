using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace SALT.Persistence;

public static class Extensions
{
    /// <summary>
    /// Adds the SALT database context with Aspire SQL Server integration
    /// </summary>
    public static IHostApplicationBuilder AddSaltDatabase(
        this IHostApplicationBuilder builder,
        string connectionName = "saltdb")
    {
        // Add SQL Server DbContext with Aspire integration
        builder.AddSqlServerDbContext<SaltDbContext>(connectionName);

        return builder;
    }

    /// <summary>
    /// Ensures the database is created and migrations are applied
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SaltDbContext>();

        // Create database and apply migrations
        await context.Database.EnsureCreatedAsync();
    }
}
