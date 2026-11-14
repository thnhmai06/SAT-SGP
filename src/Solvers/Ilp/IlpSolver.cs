using Gurobi;
using SGP.Domain;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Ilp;

/// <summary>Solves with Gurobi, on the NSE constraints as a feasibility model.</summary>
public sealed class IlpSolver : ISolver
{
    /// <inheritdoc />
    public string Name => "ilp";

    /// <inheritdoc />
    public void Initialize()
    {
        using var env = new GRBEnv(true);
        env.Set(GRB.IntParam.OutputFlag, 0);
        env.Start();
    }

    /// <inheritdoc />
    public ISolverModel Build(Instance instance, int threads)
    {
        return new NseModel(instance, threads);
    }
}