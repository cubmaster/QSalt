using Microsoft.Extensions.DependencyInjection;
using SALT.Optimization.Compiler;
using SALT.Optimization.Quantum;

namespace SALT.Optimization.Orchestrator;

public static class Extensions
{
    /// <summary>
    /// Adds optimization services to the dependency injection container
    /// </summary>
    public static IServiceCollection AddOptimizationServices(this IServiceCollection services)
    {
        // Register optimization services
        services.AddScoped<IOptimizationProblemCompiler, OptimizationProblemCompiler>();
        services.AddScoped<IQuantumSolverService, QuantumSolverService>();
        services.AddScoped<IOptimizationOrchestrator, OptimizationOrchestrator>();

        // Register explainability event publisher (in-memory for now)
        services.AddSingleton<IExplainabilityEventPublisher, InMemoryExplainabilityEventPublisher>();

        return services;
    }
}

/// <summary>
/// In-memory implementation of event publisher (for Phase 3)
/// Will be replaced with Redis Pub/Sub or SignalR in Phase 4
/// </summary>
public class InMemoryExplainabilityEventPublisher : IExplainabilityEventPublisher
{
    private readonly Dictionary<Guid, List<ExplainabilityEvent>> _events = new();

    public Task PublishAsync(Guid runId, ExplainabilityEvent evt)
    {
        lock (_events)
        {
            if (!_events.ContainsKey(runId))
            {
                _events[runId] = new List<ExplainabilityEvent>();
            }

            _events[runId].Add(evt);
        }

        return Task.CompletedTask;
    }

    public List<ExplainabilityEvent> GetEvents(Guid runId)
    {
        lock (_events)
        {
            return _events.TryGetValue(runId, out var events)
                ? new List<ExplainabilityEvent>(events)
                : new List<ExplainabilityEvent>();
        }
    }
}
