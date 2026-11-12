using SGP.Domain;
using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>The repeats of one solver on one instance, read as a single result.</summary>
/// <param name="Solver">The solver name.</param>
/// <param name="Instance">The instance.</param>
/// <param name="Runs">The repeats made, in any order.</param>
internal sealed record InstanceResult(string Solver, Instance Instance, IReadOnlyList<RunRecord> Runs)
{
    /// <summary>The repeats that reached an answer.</summary>
    public IReadOnlyList<RunRecord> SolvedRuns { get; } = [.. Runs.Where(r => r.Status.IsSolved())];

    /// <summary>
    ///     Whether the median total time is within the limit, counting a failed run as infinite: most repeats reached an
    ///     answer.
    /// </summary>
    public bool Solved => SolvedRuns.Count * 2 > Runs.Count;

    /// <summary>The answer when solved, or <see langword="null" />.</summary>
    public RunStatus? Answer => Solved ? SolvedRuns.OrderBy(r => r.Repetition).First().Status : null;

    /// <summary>The median total time of the solved repeats when solved, or <see langword="null" />.</summary>
    public double? MedianTotal => Solved ? Stats.Median(SolvedRuns.Select(r => r.TotalSeconds!.Value)) : null;

    /// <summary>The answer, or for an unsolved instance the first failure.</summary>
    public RunStatus Status => Answer ?? Runs.OrderBy(r => r.Repetition).First(r => !r.Status.IsSolved()).Status;

    /// <summary>Counts the repeats that ended with a status.</summary>
    public int Count(RunStatus status)
    {
        return Runs.Count(r => r.Status == status);
    }
}