using SGP.Domain;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Sat;

/// <summary>Solves with Kissat. The encoding is not written yet, so every instance is <see cref="SolveStatus.Unknown" />.</summary>
public sealed class SatSolver : ISolver
{
    /// <inheritdoc />
    public string Name => "sat";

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