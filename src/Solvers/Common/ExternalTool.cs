using System.Diagnostics;
using System.Text;

namespace SGP.Solvers.Common;

/// <summary>What an external tool did.</summary>
/// <param name="ExitCode">The exit code, or -1 when the tool was killed for running past its limit.</param>
/// <param name="Output">Everything the tool wrote to stdout.</param>
/// <param name="TimedOut">Whether the tool outlived its limit and was killed.</param>
public sealed record ToolResult(int ExitCode, string Output, bool TimedOut);

/// <summary>Runs a solver program that lives outside this process.</summary>
public static class ExternalTool
{
    /// <summary>Finds a program from an environment variable or, failing that, a default path or a name on the PATH.</summary>
    /// <param name="variable">The environment variable that may hold a path.</param>
    /// <param name="fallback">The path or name used when the variable is empty.</param>
    /// <exception cref="InvalidOperationException">The program cannot be found.</exception>
    public static string Find(string variable, string fallback)
    {
        var name = Environment.GetEnvironmentVariable(variable) is { Length: > 0 } set ? set : fallback;

        if (Path.IsPathRooted(name))
            return File.Exists(name)
                ? name
                : throw new InvalidOperationException($"{name} does not exist. Set {variable}.");

        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries)
               .Select(dir => Path.Combine(dir, name)).FirstOrDefault(File.Exists) ??
               throw new InvalidOperationException($"{name} is not on the PATH. Set {variable}.");
    }

    /// <summary>
    ///     Runs a program to the end or until its limit and collects stdout. Every line it prints also goes to the
    ///     <see cref="SolverLog" />.
    /// </summary>
    /// <param name="program">The program to run.</param>
    /// <param name="args">Its arguments.</param>
    /// <param name="timeLimit">The longest it may run, or <see cref="Timeout.InfiniteTimeSpan" /> for no limit.</param>
    public static ToolResult Run(string program, IEnumerable<string> args, TimeSpan timeLimit)
    {
        var info = new ProcessStartInfo(program)
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };

        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        var output = new StringBuilder();
        using var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null)
                return;

            output.Append(e.Data).Append('\n');

            // A model is thousands of value lines that say nothing about progress.
            if (!e.Data.StartsWith("v ", StringComparison.Ordinal))
                SolverLog.Write(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                SolverLog.Write(e.Data);
        };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var timedOut = !process.WaitForExit(timeLimit == Timeout.InfiniteTimeSpan
            ? -1
            : (int)Math.Ceiling(timeLimit.TotalMilliseconds));

        if (timedOut)
            process.Kill(true);

        // Without a timeout this also waits for the last output line to be handled.
        process.WaitForExit();

        return new ToolResult(timedOut ? -1 : process.ExitCode, output.ToString(), timedOut);
    }
}
