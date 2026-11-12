using SGP.Domain;
using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>Decides the next run of the sweep for one solver and one (groups, group size) pair.</summary>
/// <remarks>
///     The decision depends only on the runs already made, so a sweep that was interrupted continues exactly where it
///     stopped
///     by planning again from the saved runs. Weeks are tried from 2 upwards, then the first week that cannot have a
///     schedule,
///     <see cref="Instance.MaxWeeks" /> + 1, is always tried once to prove it unsatisfiable.
/// </remarks>
public sealed class SweepPlanner(int reps)
{
    /// <summary>Finds the next run, or <see langword="null" /> when the pair is finished.</summary>
    /// <param name="solver">The solver name.</param>
    /// <param name="groups">The number of groups.</param>
    /// <param name="groupSize">The number of players per group.</param>
    /// <param name="timeout">The timeout to put on the run.</param>
    /// <param name="records">The runs made so far, from every solver.</param>
    public RunRequest? Next(string solver, int groups, int groupSize, TimeSpan timeout,
        IReadOnlyList<RunRecord> records)
    {
        var instance = new Instance(groups, groupSize, 1);
        var mine = records
            .Where(r => r.Solver == solver && r.Instance.Groups == groups && r.Instance.GroupSize == groupSize)
            .ToLookup(r => r.Instance.Weeks);

        // Stopping a sweep needs only this solver's own results, so other solvers never change what it runs.
        for (var weeks = 2; weeks <= instance.MaxWeeks; weeks++)
        {
            var runs = mine[weeks].ToArray();

            if (Missing(runs) is { } rep)
                return new RunRequest(solver, instance.WithWeeks(weeks), rep, timeout);

            // Unsatisfied inside the limit still ends the sweep, since a schedule for more weeks contains one for fewer.
            if (!Held(runs) || runs.OrderBy(r => r.Repetition).First().Status != RunStatus.Satisfied)
                break;
        }

        var probeWeeks = instance.MaxWeeks + 1;

        return Missing(mine[probeWeeks].ToArray()) is { } probe
            ? new RunRequest(solver, instance.WithWeeks(probeWeeks), probe, timeout)
            : null;
    }

    // The first repetition decides whether more are worth running: a solver that fails once is not repeated.
    private int? Missing(RunRecord[] runs)
    {
        if (runs.Length == 0)
            return 1;

        if (!runs.OrderBy(r => r.Repetition).First().Status.IsSolved() || runs.Length >= reps)
            return null;

        return Enumerable.Range(1, reps).First(rep => runs.All(r => r.Repetition != rep));
    }

    // An instance holds when most of its runs reached an answer, the same as a median that counts a failure as infinite.
    private static bool Held(RunRecord[] runs)
    {
        return runs.Count(r => r.Status.IsSolved()) * 2 > runs.Length;
    }
}