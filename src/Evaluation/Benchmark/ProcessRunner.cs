using System.Globalization;
using SGP.Solvers.Contracts;

namespace SGP.Evaluation.Benchmark;

/// <summary>Runs each request as a child process of the <c>worker</c> command and decides the verdict.</summary>
/// <remarks>Separate processes give every run its own memory to measure and let a hung native solver be killed cleanly.</remarks>
public sealed class ProcessRunner(
    string fileName,
    IReadOnlyList<string> leadingArgs,
    string outDir,
    int threads,
    TimeSpan? grace = null) : IInstanceRunner
{
    /// <summary>How long past the timeout a process may live before it is killed.</summary>
    public static readonly TimeSpan Grace = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    public RunRecord Run(RunRequest request, CancellationToken cancel = default)
    {
        var instance = request.Instance;
        var stem = Stem(request);
        var log = LogFile(request);

        // A resumed run starts a fresh log, so the log shows only this run.
        if (File.Exists(log))
            File.Delete(log);

        var spec = new LaunchSpec(fileName,
        [
            .. leadingArgs, "worker", request.Solver,
            instance.Groups.ToString(CultureInfo.InvariantCulture),
            instance.GroupSize.ToString(CultureInfo.InvariantCulture),
            instance.Weeks.ToString(CultureInfo.InvariantCulture),
            TimeLimit.ToSeconds(request.Timeout).ToString(CultureInfo.InvariantCulture),
            threads.ToString(CultureInfo.InvariantCulture)
        ], new Dictionary<string, string> { ["SGP_LOG"] = log });

        // A run with no limit is never killed for taking long.
        var hardLimit = request.Timeout.IsUnlimited() ? request.Timeout : request.Timeout + (grace ?? Grace);
        var launch = ProcessLauncher.Run(spec, stem + ".out", stem + ".err", hardLimit, cancel);

        return Decide(request, launch, File.ReadAllText(stem + ".out"), File.ReadAllText(stem + ".err"));
    }

    /// <summary>Gets the file a run writes its solver log to while it goes on.</summary>
    public string LogFile(RunRequest request)
    {
        return Path.GetFullPath(Stem(request) + ".log");
    }

    private string Stem(RunRequest request)
    {
        var instance = request.Instance;

        return Path.Combine(outDir, request.Solver,
            $"{instance.Groups}-{instance.GroupSize}-{instance.Weeks}-r{request.Repetition}");
    }

    /// <summary>
    ///     Turns what a process did into a verdict. The harness decides; the solver's own status is only a claim to
    ///     check.
    /// </summary>
    internal static RunRecord Decide(RunRequest request, LaunchResult launch, string stdout, string stderr)
    {
        if (launch.Killed)
            return Record(RunStatus.Timeout, "killed after the hard limit");

        if (launch.ExitCode != 0)
            return Record(RunStatus.Error,
                stderr.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ??
                $"exit code {launch.ExitCode}");

        WireReport report;

        try
        {
            report = Wire.Parse(stdout);
        }
        catch (FormatException e)
        {
            return Record(RunStatus.Error, e.Message);
        }

        if (report.Status == SolveStatus.Unknown)
            return Record(RunStatus.Timeout,
                report.Rounds.Count == 0
                    ? "solver gave up"
                    : $"solver gave up; best schedule repeats {Repeats(report.Rounds)} meetings", report);

        if (!request.Timeout.IsUnlimited() && report.Total > request.Timeout)
            return Record(RunStatus.Timeout, "solver ran past the timeout", report);

        if (report.Status == SolveStatus.Unsatisfied)
            return Record(RunStatus.Unsatisfied,
                report.Rounds.Count == 0 ? "" : $"best schedule repeats {Repeats(report.Rounds)} meetings", report);

        return SolutionValidator.Check(request.Instance, report.Rounds) is { } error
            ? Record(RunStatus.InvalidSolution, error, report)
            : Record(RunStatus.Satisfied, "", report);

        RunRecord Record(RunStatus status, string detail, WireReport? rp = null)
        {
            return new RunRecord(
                request.Solver, request.Instance, request.Repetition, status,
                rp?.PrepNanos / 1e9, rp?.SolveNanos / 1e9,
                launch.Wall.TotalSeconds, launch.PeakRssTreeMb, launch.PeakRssMaxProcMb, launch.ExitCode, detail,
                rp?.Rounds is { Count: > 0 } rounds ? rounds : null);
        }
    }

    // A pair that meets k times counts k - 1 repeats.
    private static int Repeats(IReadOnlyList<int[][]> rounds)
    {
        var met = new HashSet<(int, int)>();

        return (from round in rounds
            from members in round
            from i in Enumerable.Range(0, members.Length)
            from j in Enumerable.Range(i + 1, members.Length - i - 1)
            select (Math.Min(members[i], members[j]), Math.Max(members[i], members[j]))).Count(pair => !met.Add(pair));
    }
}