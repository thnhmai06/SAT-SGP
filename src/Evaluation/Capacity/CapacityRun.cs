using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>Sweeps every solver over every pair, saving each run, and writes the report when done.</summary>
/// <param name="config">The settings of the sweep.</param>
/// <param name="runner">Makes the runs.</param>
/// <param name="outDir">The folder that holds <c>raw.csv</c>, <c>metadata.json</c> and the report.</param>
public sealed class CapacityRun(CapacityConfig config, IInstanceRunner runner, string outDir)
{
    private readonly SweepPlanner planner = new(config.Reps);

    /// <summary>Makes every run still missing, then writes the report. Runs already saved are not made again.</summary>
    /// <param name="solvers">The names of the solvers to sweep.</param>
    /// <param name="progress">Told about each run as it finishes.</param>
    /// <param name="cancel">Stops the sweep; the saved runs stay and a later call continues from them.</param>
    /// <exception cref="InvalidOperationException">The folder holds a run made with other settings.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancel" /> was cancelled.</exception>
    public void Run(IReadOnlyList<string> solvers, IProgress<RunRecord>? progress, CancellationToken cancel)
    {
        Metadata.Ensure(outDir, config);
        var log = new RawLog(Path.Combine(outDir, "raw.csv"), config.Parallelism);
        var chains = from solver in solvers from pair in config.Pairs select (solver, pair.Groups, pair.GroupSize);

        Parallel.ForEach(chains,
            new ParallelOptions { MaxDegreeOfParallelism = config.Parallelism, CancellationToken = cancel }, chain =>
            {
                while (planner.Next(chain.solver, chain.Groups, chain.GroupSize, config.Timeout, log.Records) is
                       { } request)
                {
                    var record = runner.Run(request, cancel);
                    log.Append(record);
                    progress?.Report(record);
                }
            });

        // Runs of solvers not named now stay in the report, so continuing with one solver does not rewrite the comparison without the others.
        ReportWriter.Write(outDir, config,
            [.. solvers, .. log.Records.Select(r => r.Solver).Distinct().Except(solvers).Order()], log.Records);
    }
}