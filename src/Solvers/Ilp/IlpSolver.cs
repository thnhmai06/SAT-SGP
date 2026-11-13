using Gurobi;
using SGP.Domain;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Ilp;

/// <summary>Solves with Gurobi, using pair variables and a penalty for repeated meetings.</summary>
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
        return new PairModel(instance, threads);
    }
}
