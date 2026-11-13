using System.Text.RegularExpressions;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Cp;

/// <summary>Reads what <c>cpoptimizer</c> prints.</summary>
public static partial class CpoOutput
{
    /// <summary>
    ///     Turns the printed result into an outcome: a printed solution is Satisfied, "Infeasible problem." is
    ///     Unsatisfied, and anything else, such as a time limit with no solution, is Unknown.
    /// </summary>
    public static SolveOutcome Read(string output, Layout layout)
    {
        if (output.Contains("Infeasible problem."))
            return new SolveOutcome(SolveStatus.Unsatisfied);

        var groupOf = new int[layout.Weeks][];
        groupOf[0] = layout.FirstWeek();

        for (var t = 1; t < layout.Weeks; t++)
            groupOf[t] = new int[layout.Players];

        var seen = 0;

        foreach (Match line in Assignment().Matches(output))
        {
            groupOf[int.Parse(line.Groups[2].Value)][int.Parse(line.Groups[1].Value)] = int.Parse(line.Groups[3].Value);
            seen++;
        }

        foreach (Match line in Pair().Matches(output))
        {
            groupOf[int.Parse(line.Groups[1].Value)][int.Parse(line.Groups[4].Value)] = int.Parse(line.Groups[2].Value);
            seen++;
        }

        if (seen != layout.Players * (layout.Weeks - 1))
            return new SolveOutcome(SolveStatus.Unknown);

        return new SolveOutcome(SolveStatus.Satisfied, Schedule.ToMatch(Schedule.Rounds(layout, groupOf)));
    }

    [GeneratedRegex(@"^X(\d+)_(\d+) = intVar\((\d+)\);", RegexOptions.Multiline)]
    private static partial Regex Assignment();

    [GeneratedRegex(@"^Y(\d+)_(\d+)_(\d+) = intVar\((\d+)\);", RegexOptions.Multiline)]
    private static partial Regex Pair();
}