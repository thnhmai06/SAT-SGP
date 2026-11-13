using System.Diagnostics;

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

    /// <summary>Runs a program to the end or until its limit and collects stdout.</summary>
    /// <param name="program">The program to run.</param>
    /// <param name="args">Its arguments.</param>
    /// <param name="timeLimit">The longest it may run, or <see cref="Timeout.InfiniteTimeSpan" /> for no limit.</param>
    public static ToolResult Run(string program, IEnumerable<string> args, TimeSpan timeLimit)
    {
        var info = new ProcessStartInfo(program)
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };

        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        var timedOut = !process.WaitForExit(timeLimit == Timeout.InfiniteTimeSpan
            ? -1
            : (int)Math.Ceiling(timeLimit.TotalMilliseconds));

        if (timedOut)
            process.Kill(true);

        process.WaitForExit();
        Task.WaitAll(output, error);

        return new ToolResult(timedOut ? -1 : process.ExitCode, output.Result, timedOut);
    }
}