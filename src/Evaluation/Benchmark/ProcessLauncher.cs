using System.Diagnostics;

namespace SGP.Evaluation.Benchmark;

/// <summary>A program, its arguments and the environment variables it gets on top of the harness's own.</summary>
public sealed record LaunchSpec(
    string FileName,
    IReadOnlyList<string> Args,
    IReadOnlyDictionary<string, string>? Environment = null);

/// <summary>What the launcher saw of a finished process.</summary>
/// <param name="ExitCode">The exit code, or -1 when the process was killed.</param>
/// <param name="Wall">The real time from start to exit.</param>
/// <param name="Killed">Whether the process outlived the hard limit and was killed with all its descendants.</param>
/// <param name="PeakRssTreeMb">The highest sampled total resident memory of the process tree.</param>
/// <param name="PeakRssMaxProcMb">The highest resident memory reached by any single process of the tree.</param>
public sealed record LaunchResult(
    int ExitCode,
    TimeSpan Wall,
    bool Killed,
    double PeakRssTreeMb,
    double PeakRssMaxProcMb);

/// <summary>Runs a program as a child process, measuring its time and memory.</summary>
/// <remarks>
///     Output goes straight to files and is never read through a pipe, so a chatty child cannot fill a pipe and hang.
///     Memory is polled every 5 ms for the first 200 ms and every 50 ms after, so a process that lives only a few
///     milliseconds can be under-measured.
/// </remarks>
public static class ProcessLauncher
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan EarlyInterval = TimeSpan.FromMilliseconds(5);
    private static readonly TimeSpan EarlyPeriod = TimeSpan.FromMilliseconds(200);

    /// <summary>Runs a program until it exits or outlives the hard limit.</summary>
    /// <param name="spec">The program to run.</param>
    /// <param name="outFile">The file that receives stdout.</param>
    /// <param name="errFile">The file that receives stderr.</param>
    /// <param name="hardLimit">
    ///     The longest the process may live before it is killed, or
    ///     <see cref="Timeout.InfiniteTimeSpan" /> for never.
    /// </param>
    /// <param name="cancel">Cancels the run: the process tree is killed and nothing is reported.</param>
    /// <exception cref="PlatformNotSupportedException">The platform is not Linux.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancel" /> was cancelled.</exception>
    public static LaunchResult Run(LaunchSpec spec, string outFile, string errFile, TimeSpan hardLimit,
        CancellationToken cancel = default)
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("Memory sampling reads /proc, so the launcher needs Linux.");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile))!);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(errFile))!);

        // exec replaces the shell with the program, so the process we watch is the program and the files get its output.
        // setsid puts the program in its own session: a Ctrl+C in the terminal then reaches only this process, which kills the tree itself,
        // and no run is cut short by the signal and mistaken for a failure of the solver.
        var info = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, RedirectStandardInput = true };
        info.ArgumentList.Add("-c");
        info.ArgumentList.Add("exec setsid -w \"$@\" >\"$SGP_OUT\" 2>\"$SGP_ERR\"");
        info.ArgumentList.Add("sh");
        info.ArgumentList.Add(spec.FileName);

        foreach (var arg in spec.Args)
            info.ArgumentList.Add(arg);

        foreach (var (name, value) in spec.Environment ?? new Dictionary<string, string>())
            info.Environment[name] = value;

        info.Environment["SGP_OUT"] = outFile;
        info.Environment["SGP_ERR"] = errFile;

        var clock = Stopwatch.StartNew();
        using var process = Process.Start(info)!;
        process.StandardInput.Close();

        double peakTree = 0, peakProc = 0;
        var killed = false;

        do
        {
            Sample(process.Id, ref peakTree, ref peakProc);

            if (cancel.IsCancellationRequested)
            {
                ProcessTree.Kill(process.Id);
                process.WaitForExit();
                cancel.ThrowIfCancellationRequested();
            }

            if (!hardLimit.IsUnlimited() && clock.Elapsed > hardLimit)
            {
                killed = true;
                ProcessTree.Kill(process.Id);
                break;
            }
        } while (!process.WaitForExit(clock.Elapsed < EarlyPeriod ? EarlyInterval : PollInterval));

        process.WaitForExit();
        clock.Stop();
        cancel.ThrowIfCancellationRequested();

        return new LaunchResult(killed ? -1 : process.ExitCode, clock.Elapsed, killed, peakTree, peakProc);
    }

    private static void Sample(int root, ref double peakTree, ref double peakProc)
    {
        double sum = 0;

        foreach (var pid in ProcessTree.Snapshot(root))
        {
            if (ProcessTree.Memory(pid) is not var (rss, peak))
                continue;

            sum += rss;
            peakProc = Math.Max(peakProc, peak);
        }

        peakTree = Math.Max(peakTree, sum);
    }
}