namespace SGP.Solvers.Common;

/// <summary>
///     The log of the current run: a file the harness names in the <c>SGP_LOG</c> environment variable and shows while
///     the run goes on. Without the variable nothing is logged.
/// </summary>
public static class SolverLog
{
    private static readonly Lock Gate = new();
    private static StreamWriter? _writer;

    /// <summary>The log file, or <see langword="null" /> when the run is not logged.</summary>
    public static string? Path { get; } =
        Environment.GetEnvironmentVariable("SGP_LOG") is { Length: > 0 } path ? path : null;

    /// <summary>Appends a line to the log.</summary>
    public static void Write(string line)
    {
        if (Path is null)
            return;

        lock (Gate)
        {
            // One writer for the whole run, flushed per line so the harness sees each line at once.
            _writer ??= new StreamWriter(new FileStream(Path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                { AutoFlush = true };
            _writer.WriteLine(line);
        }
    }
}
