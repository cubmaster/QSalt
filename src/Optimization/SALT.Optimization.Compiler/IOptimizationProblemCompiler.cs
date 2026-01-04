using SALT.Domain;

namespace SALT.Optimization.Compiler;

/// <summary>
/// Compiles a tax optimization problem into a quantum-solvable format
/// </summary>
public interface IOptimizationProblemCompiler
{
    /// <summary>
    /// Compiles a tax case and baseline tax into an optimization problem
    /// </summary>
    /// <param name="taxCase">The tax case to optimize</param>
    /// <param name="baselineTax">The baseline tax amount (no optimizations)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Compiled optimization problem ready for quantum solving</returns>
    Task<OptimizationProblem> CompileAsync(
        TaxCase taxCase,
        decimal baselineTax,
        CancellationToken cancellationToken = default);
}
