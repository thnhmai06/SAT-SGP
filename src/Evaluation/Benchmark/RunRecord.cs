using SGP.Domain;

namespace SGP.Evaluation.Benchmark;

/// <summary>Everything measured and decided about one run of one solver on one instance.</summary>
/// <param name="Solver">The solver name.</param>
/// <param name="Instance">The instance that was run.</param>
/// <param name="Repetition">The 1-based number of this run among the repeats of the same instance.</param>
/// <param name="Status">The verdict of the harness.</param>
/// <param name="PrepSeconds">
///     The model-building time the solver reported, or <see langword="null" /> when no output could
///     be read.
/// </param>
/// <param name="SolveSeconds">
///     The solving time the solver reported, or <see langword="null" /> when no output could be
///     read.
/// </param>
/// <param name="WallSeconds">The real time of the whole process, measured by the harness.</param>
/// <param name="PeakRssTreeMb">The highest total resident memory of the process and all its descendants, sampled.</param>
/// <param name="PeakRssMaxProcMb">The highest resident memory reached by any single process of the tree.</param>
/// <param name="ExitCode">The exit code of the process, or -1 when it was killed.</param>
/// <param name="Detail">A short explanation when the status is not Satisfied or Unsatisfied.</param>
/// <param name="Rounds">
///     The schedule of the run, if it gave one: per round, per group, the player ids. It is valid when
///     the run is satisfied and the best one found otherwise. Not saved to CSV.
/// </param>
public sealed record RunRecord(
    string Solver,
    Instance Instance,
    int Repetition,
    RunStatus Status,
    double? PrepSeconds,
    double? SolveSeconds,
    double WallSeconds,
    double PeakRssTreeMb,
    double PeakRssMaxProcMb,
    int ExitCode,
    string Detail,
    IReadOnlyList<int[][]>? Rounds = null)
{
    /// <summary>Preparation plus solving, or <see langword="null" /> when either is unknown.</summary>
    public double? TotalSeconds => PrepSeconds + SolveSeconds;

    /// <summary>The wall time not spent preparing or solving: runtime start, licence and I/O.</summary>
    public double? OverheadSeconds => WallSeconds - TotalSeconds;
}