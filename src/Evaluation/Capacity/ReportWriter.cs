using System.Globalization;
using SGP.Domain;
using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>Writes <c>summary.csv</c>, <c>metrics.csv</c>, <c>profile.csv</c> and <c>scaling.csv</c> from the saved runs.</summary>
/// <remarks>
///     The instances compared are those that at least one solver ran. A solver that did not run one, because its sweep
///     stopped earlier, counts as 2 times the limit in PAR-2 and as unsolved in the profile.
/// </remarks>
public static class ReportWriter
{
    private const string NotRun = "NOT_RUN";

    /// <summary>Writes the four report files into <paramref name="outDir" />.</summary>
    /// <param name="outDir">The output folder.</param>
    /// <param name="config">The settings the runs were made with.</param>
    /// <param name="solvers">The solvers to report on, including any that ran nothing.</param>
    /// <param name="records">The saved runs, as written by the sweep.</param>
    public static void Write(string outDir, CapacityConfig config, IReadOnlyList<string> solvers,
        IReadOnlyList<RunRecord> records)
    {
        var results = Verdicts.Reconcile(records)
            .GroupBy(r => (r.Solver, r.Instance))
            .Select(g => new InstanceResult(g.Key.Solver, g.Key.Instance, [.. g]))
            .ToDictionary(r => (r.Solver, r.Instance));
        var common = results.Keys.Select(k => k.Instance).Distinct().OrderBy(i => i.Groups).ThenBy(i => i.GroupSize)
            .ThenBy(i => i.Weeks).ToList();

        File.WriteAllLines(Path.Combine(outDir, "summary.csv"), Summary(solvers, common, results));
        File.WriteAllLines(Path.Combine(outDir, "scaling.csv"), Scaling(solvers, common, results));
        File.WriteAllLines(Path.Combine(outDir, "profile.csv"), Profile(solvers, common, results));
        File.WriteAllLines(Path.Combine(outDir, "metrics.csv"), Metrics(config, solvers, common, results, records));
    }

    private static IEnumerable<string> Summary(IReadOnlyList<string> solvers, List<Instance> common,
        Dictionary<(string, Instance), InstanceResult> results)
    {
        yield return
            "solver,g,p,w,n,expected,runs,sat,unsat,timeout,error,invalid_solution,invalid_unsat,status,solved,median_prep_s,median_solve_s,median_total_s,median_wall_s,iqr_total_s,cv_total,median_rss_mb";

        foreach (var solver in solvers)
        foreach (var instance in common)
        {
            var expected = instance.Weeks > instance.MaxWeeks ? "UNSAT" : "";
            var head =
                $"{solver},{instance.Groups},{instance.GroupSize},{instance.Weeks},{instance.Players},{expected}";

            if (!results.TryGetValue((solver, instance), out var r))
            {
                yield return $"{head},0,0,0,0,0,0,0,{NotRun},n,,,,,,,";
                continue;
            }

            var totals = r.SolvedRuns.Select(x => x.TotalSeconds!.Value).ToArray();

            yield return string.Join(',', head, r.Runs.Count, r.Count(RunStatus.Satisfied),
                r.Count(RunStatus.Unsatisfied), r.Count(RunStatus.Timeout), r.Count(RunStatus.Error),
                r.Count(RunStatus.InvalidSolution), r.Count(RunStatus.InvalidUnsatisfied), r.Status.Name(),
                r.Solved ? "y" : "n",
                Num(Stats.Median(r.SolvedRuns.Select(x => x.PrepSeconds!.Value))),
                Num(Stats.Median(r.SolvedRuns.Select(x => x.SolveSeconds!.Value))), Num(r.MedianTotal),
                Num(Stats.Median(r.Runs.Select(x => x.WallSeconds))), Num(Stats.Iqr(totals)), Num(Stats.Cv(totals)),
                Num(Stats.Median(r.Runs.Select(x => x.PeakRssTreeMb))));
        }
    }

    private static IEnumerable<string> Scaling(IReadOnlyList<string> solvers, List<Instance> common,
        Dictionary<(string, Instance), InstanceResult> results)
    {
        yield return "solver,g,p,w,n,median_total_s,status";

        foreach (var solver in solvers)
        foreach (var instance in common)
        {
            var found = results.TryGetValue((solver, instance), out var r);

            yield return
                $"{solver},{instance.Groups},{instance.GroupSize},{instance.Weeks},{instance.Players},{Num(r?.MedianTotal)},{(found ? r!.Status.Name() : NotRun)}";
        }
    }

    // The profile compares only instances some solver solved: with no best time there is no ratio to take.
    private static IEnumerable<string> Profile(IReadOnlyList<string> solvers, List<Instance> common,
        Dictionary<(string, Instance), InstanceResult> results)
    {
        yield return "tau,solver,fraction";

        var ratios = Ratios(solvers, common, results);

        for (var i = 0; i < 100; i++)
        {
            var tau = Math.Pow(10, 3.0 * i / 99);

            foreach (var solver in solvers)
                yield return $"{Num(tau)},{solver},{Num(Rho(ratios[solver], tau))}";
        }
    }

    private static Dictionary<string, List<double>> Ratios(IReadOnlyList<string> solvers, List<Instance> common,
        Dictionary<(string, Instance), InstanceResult> results)
    {
        const double floor = 1e-6;
        var ratios = solvers.ToDictionary(s => s, _ => new List<double>());

        foreach (var instance in common)
        {
            var times = solvers.ToDictionary(s => s,
                s => results.TryGetValue((s, instance), out var r) ? r.MedianTotal : null);

            if (times.Values.All(t => t is null))
                continue;

            var best = Math.Max(times.Values.Where(t => t is not null).Min()!.Value, floor);

            foreach (var solver in solvers)
                ratios[solver].Add(times[solver] is { } t ? Math.Max(t, floor) / best : double.PositiveInfinity);
        }

        return ratios;
    }

    private static double? Rho(List<double> ratios, double tau)
    {
        return ratios.Count == 0 ? null : (double)ratios.Count(r => r <= tau) / ratios.Count;
    }

    private static IEnumerable<string> Metrics(CapacityConfig config, IReadOnlyList<string> solvers,
        List<Instance> common, Dictionary<(string, Instance), InstanceResult> results, IReadOnlyList<RunRecord> records)
    {
        yield return "metric,solver,value";

        var ratios = Ratios(solvers, common, results);
        var reconciled = Verdicts.Reconcile(records);

        // A failed instance costs twice the limit; with no limit, twice the slowest solved instance stands in for it.
        var penalty = 2.0 * (config.Timeout.IsUnlimited()
            ? results.Values.Where(r => r.Solved).Select(r => r.MedianTotal!.Value).DefaultIfEmpty(0).Max()
            : config.TimeoutSeconds);

        foreach (var solver in solvers)
        {
            var mine = common.Select(i => results.GetValueOrDefault((solver, i))).Where(r => r is not null)
                .Select(r => r!).ToList();
            var solved = mine.Where(r => r.Solved).ToList();
            var runs = reconciled.Where(r => r.Solver == solver).ToList();
            var solvedRuns = solved.SelectMany(r => r.SolvedRuns).ToList();
            var repeated = solved.Where(r => r.SolvedRuns.Count >= 2).ToList();
            var others = common
                .Where(i => solvers.Any(o => o != solver && results.TryGetValue((o, i), out var r) && r.Solved))
                .ToHashSet();

            IEnumerable<(string Name, string Value)> rows =
            [
                ("sat_solved", solved.Count(r => r.Answer == RunStatus.Satisfied).ToString()),
                ("unsat_proven", solved.Count(r => r.Answer == RunStatus.Unsatisfied).ToString()),
                ("timeout_runs", runs.Count(r => r.Status == RunStatus.Timeout).ToString()),
                ("error_runs", runs.Count(r => r.Status == RunStatus.Error).ToString()),
                ("invalid_solution_runs", runs.Count(r => r.Status == RunStatus.InvalidSolution).ToString()),
                ("invalid_unsat_runs", runs.Count(r => r.Status == RunStatus.InvalidUnsatisfied).ToString()),
                ("wmax_by_pair", WMax(config, solver, results)),
                ("unique_solved", solved.Count(r => !others.Contains(r.Instance)).ToString()),
                ("median_total_s", Num(Stats.Median(solved.Select(r => r.MedianTotal!.Value)))),
                ("par2_s",
                    Num(common.Count == 0
                        ? null
                        : common.Average(i =>
                            results.GetValueOrDefault((solver, i)) is { Solved: true } r
                                ? r.MedianTotal!.Value
                                : penalty))),
                ("median_prep_s", Num(Stats.Median(solvedRuns.Select(r => r.PrepSeconds!.Value)))),
                ("median_solve_s", Num(Stats.Median(solvedRuns.Select(r => r.SolveSeconds!.Value)))),
                ("median_total_sat_s",
                    Num(Stats.Median(solved.Where(r => r.Answer == RunStatus.Satisfied)
                        .Select(r => r.MedianTotal!.Value)))),
                ("median_total_unsat_s",
                    Num(Stats.Median(solved.Where(r => r.Answer == RunStatus.Unsatisfied)
                        .Select(r => r.MedianTotal!.Value)))),
                ("median_overhead_s", Num(Stats.Median(solvedRuns.Select(r => r.OverheadSeconds!.Value)))),
                ("median_cv",
                    Num(Stats.Median(repeated
                        .Select(r => Stats.Cv(r.SolvedRuns.Select(x => x.TotalSeconds!.Value).ToArray()))
                        .Where(v => v is not null).Select(v => v!.Value)))),
                ("median_iqr_s",
                    Num(Stats.Median(repeated.Select(r =>
                        Stats.Iqr(r.SolvedRuns.Select(x => x.TotalSeconds!.Value))!.Value)))),
                ("rho_tau2", Num(Rho(ratios[solver], 2))),
                ("rho_tau10", Num(Rho(ratios[solver], 10))),
                ("median_peak_rss_mb", Num(Stats.Median(runs.Select(r => r.PeakRssTreeMb)))),
                ("max_peak_rss_mb", Num(runs.Count == 0 ? null : runs.Max(r => r.PeakRssTreeMb))),
                ("invalid_total",
                    runs.Count(r => r.Status is RunStatus.InvalidSolution or RunStatus.InvalidUnsatisfied).ToString())
            ];

            foreach (var (name, value) in rows)
                yield return $"{name},{solver},{value}";
        }
    }

    // The largest w for which every w from 2 up was solved with a schedule; 1 stands for "not even two weeks", since one week always works.
    private static string WMax(CapacityConfig config, string solver,
        Dictionary<(string, Instance), InstanceResult> results)
    {
        var parts = new List<string>();

        foreach (var (groups, size) in config.Pairs)
        {
            if (!results.Keys.Any(k => k.Item1 == solver && k.Item2.Groups == groups && k.Item2.GroupSize == size))
                continue;

            var weeks = 1;

            while (results.GetValueOrDefault((solver, new Instance(groups, size, weeks + 1))) is
                   { Answer: RunStatus.Satisfied })
                weeks++;

            parts.Add($"{groups}-{size}:{weeks}");
        }

        return string.Join(';', parts);
    }

    private static string Num(double? value)
    {
        return value?.ToString("R", CultureInfo.InvariantCulture) ?? "";
    }
}