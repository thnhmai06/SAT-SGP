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

    /// <summary>Solves one instance with each solver and writes a table of what each run measured.</summary>
    public static int Solve(Command.Solve command, TextWriter output, CancellationToken cancel)
    {
        var dir = Path.Combine(Path.GetTempPath(), "sgp-solve-" + Guid.NewGuid().ToString("N"));
        var runner = Runner(dir, 1);

        try
        {
            var runs = command.Solvers.Select(s =>
                runner.Run(new RunRequest(s, command.Instance, 1, TimeLimit.FromSeconds(command.TimeoutSeconds)),
                    cancel)).ToList();
            var records = Verdicts.Reconcile(runs);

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

            return 0;
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    /// <summary>Sweeps the grid, writing a line for each run, and leaves the CSV files in the output folder.</summary>
    public static int Capacity(Command.Capacity command, TextWriter output, CancellationToken cancel)
    {
        var config = CapacityConfig.Default with
        {
            TimeoutSeconds = command.TimeoutSeconds, Parallelism = command.Parallelism
        };
        var run = new CapacityRun(config, Runner(Path.Combine(command.OutDir, "runs"), config.Threads), command.OutDir);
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