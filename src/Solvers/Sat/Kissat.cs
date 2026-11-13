using System;
using System.IO;
using System.Threading;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Sat;

/// <summary>What Kissat concluded and, when it found a model, the value of every variable.</summary>
/// <param name="Status">The conclusion.</param>
/// <param name="Values">The truth value of variable <c>v</c> at index <c>v</c>, or empty without a model.</param>
internal sealed record KissatResult(SolveStatus Status, bool[] Values);

/// <summary>Runs the Kissat program on a formula.</summary>
internal static class Kissat
{
    /// <summary>Solves a formula, written to <paramref name="path" />, within a time limit.</summary>
    public static KissatResult Run(string program, Cnf cnf, string path, TimeSpan timeLimit)
    {
        using (var writer = new StreamWriter(path))
        {
            cnf.Write(writer);
        }

        var seconds = timeLimit == Timeout.InfiniteTimeSpan ? 0 : (int)Math.Ceiling(timeLimit.TotalSeconds);
        string[] args = seconds > 0 ? ["-q", $"--time={seconds}", path] : ["-q", path];
        // Kissat stops itself at the limit, the kill is only for a run that overshoots.
        var kill = seconds > 0 ? TimeSpan.FromSeconds(seconds + 2) : Timeout.InfiniteTimeSpan;
        var result = ExternalTool.Run(program, args, kill);

        return result.ExitCode switch
        {
            10 => new KissatResult(SolveStatus.Satisfied, Parse(result.Output, cnf.Variables)),
            20 => new KissatResult(SolveStatus.Unsatisfied, []),
            _ => new KissatResult(SolveStatus.Unknown, [])
        };
    }

    private static bool[] Parse(string output, int variables)
    {
        var values = new bool[variables + 1];

        foreach (var line in output.Split('\n'))
        {
            if (!line.StartsWith("v "))
                continue;

            foreach (var token in line.AsSpan(2).ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                if (int.Parse(token) is var literal and > 0)
                    values[literal] = true;
        }

        return values;
    }
}
