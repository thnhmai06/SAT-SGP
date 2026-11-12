using SGP.Domain;

namespace SGP.Evaluation.Benchmark;

/// <summary>One run to make.</summary>
/// <param name="Solver">The solver name.</param>
/// <param name="Instance">The instance to solve.</param>
/// <param name="Repetition">The 1-based number of this run among the repeats of the same instance.</param>
/// <param name="Timeout">The longest the solver may take in total.</param>
public sealed record RunRequest(string Solver, Instance Instance, int Repetition, TimeSpan Timeout);

/// <summary>Makes one run and reports what happened.</summary>
public interface IInstanceRunner
{
    /// <summary>Makes the run. A failing solver is reported in the record, not thrown.</summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancel" /> was cancelled; nothing is reported.</exception>
    RunRecord Run(RunRequest request, CancellationToken cancel = default);
}