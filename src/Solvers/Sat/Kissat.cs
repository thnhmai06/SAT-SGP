using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Sat;

/// <summary>What Kissat concluded and, when it found a model, the value of every variable.</summary>
/// <param name="Status">The conclusion.</param>
/// <param name="Values">The truth value of variable <c>v</c> at index <c>v</c>, or empty without a model.</param>
/// <param name="Formula">The file of the formula Kissat solved, which a proof refers to.</param>
internal sealed record KissatResult(SolveStatus Status, bool[] Values, string Formula);

/// <summary>Runs the Kissat program on a formula.</summary>
internal static class Kissat
{
    /// <summary>
    ///     Solves a formula, written to <paramref name="path" />, within a time limit. Kissat writes a DRAT proof to
    ///     <paramref name="proofPath" /> (overwritten), which only means something when the answer is unsatisfiable.
    /// </summary>
    public static KissatResult Run(string program, Cnf cnf, string path, string proofPath, TimeSpan timeLimit,
        string? breakId = null)
    {
        using (var writer = new StreamWriter(path))
        {
            cnf.Write(writer);
        }

        // TEMPORARY, for measuring: SGP_SAT_DUMP keeps a copy of the formula.
        if (Environment.GetEnvironmentVariable("SGP_SAT_DUMP") is { Length: > 0 } dump)
            File.Copy(path, dump, true);

        // TEMPORARY, for measuring: BreakID rewrites the formula first, and the proof is then about the rewritten one.
        if (breakId is not null)
        {
            var broken = path + ".broken";
            ExternalTool.Run(breakId, [path, broken], Timeout.InfiniteTimeSpan);
            path = broken;
        }

        var seconds = timeLimit == Timeout.InfiniteTimeSpan ? 0 : (int)Math.Ceiling(timeLimit.TotalSeconds);
        string[] args =
            seconds > 0 ? ["-q", "-f", $"--time={seconds}", path, proofPath] : ["-q", "-f", path, proofPath];
        // Kissat stops itself at the limit, the kill is only for a run that overshoots.
        var kill = seconds > 0 ? TimeSpan.FromSeconds(seconds + 2) : Timeout.InfiniteTimeSpan;
        var result = ExternalTool.Run(program, args, kill);

        return result.ExitCode switch
        {
            10 => new KissatResult(SolveStatus.Satisfied, Parse(result.Output), path),
            20 => new KissatResult(SolveStatus.Unsatisfied, [], path),
            _ => new KissatResult(SolveStatus.Unknown, [], path)
        };
    }

    private static bool[] Parse(string output)
    {
        var literals = output.Split('\n').Where(line => line.StartsWith("v "))
            .SelectMany(line => line[2..].Split(' ', StringSplitOptions.RemoveEmptyEntries)).Select(int.Parse)
            .Where(literal => literal > 0).ToArray();
        var values = new bool[(literals.Length == 0 ? 0 : literals.Max()) + 1];

        foreach (var literal in literals)
            values[literal] = true;

        return values;
    }
}