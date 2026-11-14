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

        // A fixed variable may be left out of the printed solution, so it starts at its fixed group.
        var groupOf = new int?[layout.Weeks][];

        for (var l = 0; l < layout.Weeks; l++)
            groupOf[l] = [.. Enumerable.Range(0, layout.Players).Select(i => layout.Fixed(l, i))];

        foreach (Match line in Assignment().Matches(output))
            groupOf[int.Parse(line.Groups[2].Value)][int.Parse(line.Groups[1].Value)] = int.Parse(line.Groups[3].Value);

        if (groupOf.Any(week => week.Any(group => group is null)))
            return new SolveOutcome(SolveStatus.Unknown);

        return new SolveOutcome(SolveStatus.Satisfied, Schedule.ToMatch(Schedule.Rounds(layout, [.. groupOf.Select(week => week.Select(group => group!.Value).ToArray())])));
    }

    [GeneratedRegex(@"^X(\d+)_(\d+) = intVar\((\d+)\);", RegexOptions.Multiline)]
    private static partial Regex Assignment();
}