using SGP.Domain;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Cp;

/// <summary>
///     Solves with IBM CP Optimizer. The encoding is not written yet, so every instance is
///     <see cref="SolveStatus.Unknown" />.
/// </summary>
public sealed class CpSolver : ISolver
{
    /// <inheritdoc />
    public string Name => "cp";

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