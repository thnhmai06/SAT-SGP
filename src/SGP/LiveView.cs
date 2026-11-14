using System.Diagnostics;
using System.Globalization;

namespace SGP;

/// <summary>
///     A block of fixed height at the bottom of the terminal that shows the run going on: what is solved, by which
///     solver, the time gone by and the last lines of the solver's log. It is redrawn in place and cleared at the end.
/// </summary>
internal sealed class LiveView(TextWriter output)
{
    private const int LogLines = 10;
    private const int Height = LogLines + 2;
    private static readonly TimeSpan Refresh = TimeSpan.FromMilliseconds(250);
    private bool _drawn;

    /// <summary>Whether the output is a terminal that can be redrawn; otherwise the view shows nothing.</summary>
    public static bool Supported => !Console.IsOutputRedirected;

    /// <summary>Shows a run until it finishes and returns its result.</summary>
    /// <param name="title">What is running, for example the instance and the solver.</param>
    /// <param name="limit">The time limit of the run, or <see cref="Timeout.InfiniteTimeSpan" /> for none.</param>
    /// <param name="log">The log file the run writes to.</param>
    /// <param name="run">The run itself.</param>
    public T Show<T>(string title, TimeSpan limit, string log, Func<T> run)
    {
        if (!Supported)
            return run();

        var clock = Stopwatch.StartNew();
        var task = Task.Run(run);

        try
        {
            while (!((IAsyncResult)task).AsyncWaitHandle.WaitOne(Refresh))
                Draw(title, clock.Elapsed, limit, log);
        }
        finally
        {
            Clear();
        }

        // Rethrows what the run threw, cancellation included, as itself rather than wrapped.
        return task.GetAwaiter().GetResult();
    }

    private void Draw(string title, TimeSpan elapsed, TimeSpan limit, string log)
    {
        // Some terminals report no width; a common width then keeps the lines readable.
        var width = Console.WindowWidth > 20 ? Console.WindowWidth - 1 : 119;
        var time = elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s" +
                   (limit == Timeout.InfiniteTimeSpan
                       ? ""
                       : " / " + limit.TotalSeconds.ToString("0", CultureInfo.InvariantCulture) + "s");
        var tail = Tail(log);
        string[] lines =
        [
            $"\u001b[1m{Fit($"{title}  {time}", width)}\u001b[0m",
            Fit(tail.Count == 0 ? "-- waiting for the solver's log --" : "-- solver log --", width),
            .. Enumerable.Range(0, LogLines).Select(i => i < tail.Count ? $"\u001b[2m{Fit(tail[i], width)}\u001b[0m" : "")
        ];

        if (_drawn)
            output.Write($"\u001b[{Height}F");

        foreach (var line in lines)
            output.Write($"\u001b[2K{line}\n");

        output.Flush();
        _drawn = true;
    }

    private void Clear()
    {
        if (!_drawn)
            return;

        output.Write($"\u001b[{Height}F\u001b[J");
        output.Flush();
        _drawn = false;
    }

    private static string Fit(string line, int width)
    {
        line = line.Replace('\t', ' ').Replace("\r", "");

        return line.Length <= width ? line : line[..(width - 1)] + "…";
    }

    // The last lines of the log, read from its end so a long log costs no more than a short one.
    private static List<string> Tail(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            stream.Seek(Math.Max(0, stream.Length - 16384), SeekOrigin.Begin);
            var text = new StreamReader(stream).ReadToEnd();

            return [.. text.Split('\n').Where(line => line.Trim().Length > 0).TakeLast(LogLines)];
        }
        catch (IOException)
        {
            return [];
        }
    }
}
