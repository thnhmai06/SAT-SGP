namespace SGP.Solvers.Contracts;

/// <summary>A built model that can be solved once.</summary>
public interface ISolverModel : IDisposable
{
    /// <summary>Solves the model. The time this takes is reported as solve time.</summary>
    /// <param name="timeLimit">
    ///     The longest the solver may run before it answers <see cref="SolveStatus.Unknown" />, or
    ///     <see cref="Timeout.InfiniteTimeSpan" /> for no limit.
    /// </param>
    SolveOutcome Solve(TimeSpan timeLimit);
}