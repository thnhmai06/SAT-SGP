using System.Globalization;
using System.Reflection;
using SGP.Evaluation.Benchmark;
using SGP.Evaluation.Capacity;

namespace SGP;

/// <summary>Runs a <see cref="Command" />, writing plain text to <paramref name="output" />.</summary>
internal static class Execution
{
    /// <summary>Runs the child-process side of a run and prints its report.</summary>
    public static int Worker(Command.Worker command, TextWriter output)
    {
        var report = Evaluation.Benchmark.Worker.Run(Registry.Find(command.Solver)!, command.Instance,
            TimeLimit.FromSeconds(command.TimeoutSeconds), command.Threads);
        Wire.Write(output, report);

        return 0;
    }

    /// <summary>
    ///     Solves each instance with each solver while a live view shows the run going on, then writes a table of what
    ///     each run measured.
    /// </summary>
    public static int Solve(Command.Solve command, TextWriter output, CancellationToken cancel)
    {
        var dir = Path.Combine(Path.GetTempPath(), "sgp-solve-" + Guid.NewGuid().ToString("N"));
        var runner = Runner(dir, 1);
        var view = new LiveView(output);
        var results = new List<(Domain.Instance Instance, IReadOnlyList<RunRecord> Records)>();
        var limit = TimeLimit.FromSeconds(command.TimeoutSeconds);

        try
        {
            foreach (var (instance, index) in command.Instances.Select((instance, index) => (instance, index)))
            {
                var runs = new List<RunRecord>();

                foreach (var (solver, number) in command.Solvers.Select((solver, number) => (solver, number)))
                {
                    var request = new RunRequest(solver, instance, 1, limit);
                    var title = $"[{index + 1}/{command.Instances.Count}] {Name(instance)}  " +
                                $"solver {solver} ({number + 1}/{command.Solvers.Count})";
                    runs.Add(view.Show(title, limit, runner.LogFile(request), () => runner.Run(request, cancel)));
                }

                results.Add((instance, Verdicts.Reconcile(runs)));
            }
        }
        finally
        {
            // Whatever finished is reported, also when the user stopped the rest.
            Report(results, command.Instances.Count > 1, output);
            Directory.Delete(dir, true);
        }

        return 0;
    }

    private static void Report(List<(Domain.Instance Instance, IReadOnlyList<RunRecord> Records)> results,
        bool headed, TextWriter output)
    {
        foreach (var (instance, records) in results)
        {
            if (headed)
                output.WriteLine($"== {Name(instance)}");

            foreach (var line in Table(records))
                output.WriteLine(line);

            foreach (var record in records.Where(r => r.Rounds is not null))
            {
                output.WriteLine();
                output.WriteLine(record.Status == RunStatus.Satisfied
                    ? $"{record.Solver} schedule:"
                    : $"{record.Solver} best schedule ({record.Detail}):");

                foreach (var line in ScheduleText.Lines(record.Rounds!))
                    output.WriteLine(line);
            }

            if (headed)
                output.WriteLine();
        }
    }

    private static string Name(Domain.Instance instance)
    {
        return $"{instance.Groups}-{instance.GroupSize}-{instance.Weeks}";
    }

    /// <summary>Sweeps the grid, writing a line for each run, and leaves the CSV files in the output folder.</summary>
    public static int Capacity(Command.Capacity command, TextWriter output, CancellationToken cancel)
    {
        var config = CapacityConfig.Default with
        {
            TimeoutSeconds = command.TimeoutSeconds, Parallelism = command.Parallelism
        };
        var runner = Runner(Path.Combine(command.OutDir, "runs"), config.Threads);
        // The live view shows one run at a time, so overlapping runs only print a line each.
        IInstanceRunner shown = config.Parallelism == 1 ? new LiveRunner(runner, new LiveView(output)) : runner;
        var run = new CapacityRun(config, shown, command.OutDir);
        var gate = new Lock();

        if (config.Parallelism > 1)
            output.WriteLine("warning: runs overlap, so timings and memory include the load of the other runs.");

        try
        {
            run.Run(command.Solvers, new Progress(record =>
            {
                lock (gate)
                {
                    output.WriteLine(
                        $"{record.Solver} {record.Instance.Groups}-{record.Instance.GroupSize}-{record.Instance.Weeks} r{record.Repetition} {record.Status.Name()} {Seconds(record.TotalSeconds)}s");
                }
            }), cancel);
        }
        catch (OperationCanceledException)
        {
            output.WriteLine("stopped; run the same command again to continue.");

            return 130;
        }

        output.WriteLine($"report written to {Path.GetFullPath(command.OutDir)}");

        return 0;
    }

    /// <summary>Lays out the metrics of finished runs as aligned columns.</summary>
    public static IEnumerable<string> Table(IReadOnlyList<RunRecord> records)
    {
        string[] header =
            ["solver", "status", "prep_s", "solve_s", "total_s", "wall_s", "overhead_s", "peak_rss_mb", "detail"];
        var rows = records.Select(r => new[]
        {
            r.Solver, r.Status.Name(), Seconds(r.PrepSeconds), Seconds(r.SolveSeconds), Seconds(r.TotalSeconds),
            Seconds(r.WallSeconds), Seconds(r.OverheadSeconds),
            r.PeakRssTreeMb.ToString("0.0", CultureInfo.InvariantCulture), r.Detail
        }).Prepend(header).ToList();
        var widths = Enumerable.Range(0, header.Length).Select(i => rows.Max(row => row[i].Length)).ToArray();

        return rows.Select(row => string.Join("  ", row.Select((cell, i) => cell.PadRight(widths[i]))).TrimEnd());
    }

    private static string Seconds(double? value)
    {
        return value?.ToString("0.000", CultureInfo.InvariantCulture) ?? "-";
    }

    // The program runs itself with the worker command; under `dotnet SGP.dll` the host is dotnet and the dll must be passed along.
    private static ProcessRunner Runner(string outDir, int threads)
    {
        var host = Environment.ProcessPath!;
        string[] lead = Path.GetFileNameWithoutExtension(host) == "dotnet"
            ? [Assembly.GetEntryAssembly()!.Location]
            : [];

        return new ProcessRunner(host, lead, outDir, threads);
    }

    private sealed class Progress(Action<RunRecord> report) : IProgress<RunRecord>
    {
        public void Report(RunRecord value)
        {
            report(value);
        }
    }
}