using SGP.Domain;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Ilp;

/// <summary>Solves with Gurobi. The encoding is not written yet, so every instance is <see cref="SolveStatus.Unknown" />.</summary>
public sealed class IlpSolver : ISolver
{
    /// <inheritdoc />
    public string Name => "ilp";

    /// <inheritdoc />
    public void Initialize()
    {
    }

    /// <inheritdoc />
    public ISolverModel Build(Instance instance, int threads)
    {
        return new Model();
    }

    private sealed class Model : ISolverModel
    {
        public SolveOutcome Solve(TimeSpan timeLimit)
        {
            return new SolveOutcome(SolveStatus.Unknown);
        }

        public void Dispose()
        {
        }
    }
}