using System.Diagnostics;
using SGP.Domain;
using SGP.Solvers.Contracts;

namespace SGP.Evaluation.Benchmark;

/// <summary>The child-process side: runs a solver and prints a <see cref="WireReport" />.</summary>
public static class Worker
{
    /// <summary>
    ///     Builds and solves an instance, timing each phase the same way for every solver. The times reported are CPU
    ///     time, including that of the solver's child processes; the time limit is real time.
    /// </summary>
    /// <param name="solver">The solver to run.</param>
    /// <param name="instance">The instance to solve.</param>
    /// <param name="timeLimit">
    ///     The limit for preparation and solving together, or <see cref="Timeout.InfiniteTimeSpan" /> for
    ///     none.
    /// </param>
    /// <param name="threads">The number of threads the solver may use.</param>
    public static WireReport Run(ISolver solver, Instance instance, TimeSpan timeLimit, int threads)
    {
        solver.Initialize();

        var start = Stopwatch.GetTimestamp();
        var cpu = CpuClock.Now();
        using var model = solver.Build(instance, threads);
        var prep = Stopwatch.GetElapsedTime(start);
        var prepCpu = CpuClock.Now() - cpu;

        cpu = CpuClock.Now();
        // The limit is for prep and solve together, so the solver gets only what prep left.
        var left = timeLimit.IsUnlimited() ? timeLimit : prep >= timeLimit ? TimeSpan.Zero : timeLimit - prep;
        var outcome = model.Solve(left);
        var solveCpu = CpuClock.Now() - cpu;

        return new WireReport(outcome.Status, prepCpu.Ticks * 100, solveCpu.Ticks * 100,
            outcome.Match is { } match ? ToRounds(match) : []);
    }

    private static int[][][] ToRounds(Match match)
    {
        // Players are numbered in the order they first appear, which gives the ids 0..n-1 the format needs.
        var ids = new Dictionary<Player, int>();

        return
        [
            .. match.Rounds.Select(round => round.Groups
                .Select(group =>
                    group.Players.Select(player => ids.TryAdd(player, ids.Count) ? ids.Count - 1 : ids[player]).Order()
                        .ToArray())
                .ToArray())
        ];
    }
}