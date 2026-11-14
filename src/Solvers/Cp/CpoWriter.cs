using System.Text;
using SGP.Solvers.Common;

namespace SGP.Solvers.Cp;

/// <summary>
///     Writes an instance as a CP Optimizer model of the NSE constraints of Kieu, Nguyen and To. <c>X{player}_{week}</c>
///     is the group of a player, so each player is in exactly one group (1) by construction; <c>distribute</c> fills
///     every group with exactly <c>p</c> players, two players share a group in at most one week (10), and fixed
///     placements (11), (12) and Liu's are single-value domains, and Liu's other constraints are <c>allDiff</c>,
///     equalities and <c>allowedAssignments</c>. The search is the solver's own.
/// </summary>
public static class CpoWriter
{
    /// <summary>Gets the name of the variable holding the group of a player in a week.</summary>
    public static string Name(int player, int week)
    {
        return $"X{player}_{week}";
    }

    private static string Name(Cell cell)
    {
        return Name(cell.Player, cell.Week);
    }

    /// <summary>Writes the model of an instance.</summary>
    public static string Write(Layout layout)
    {
        var (n, g, p, w) = (layout.Players, layout.Groups, layout.GroupSize, layout.Weeks);
        var text = new StringBuilder();

        for (var l = 0; l < w; l++)
        for (var i = 0; i < n; i++)
        {
            var (low, high) = layout.Fixed(l, i) is { } k ? (k, k) : (0, g - 1);
            text.AppendLine($"{Name(i, l)} = intVar({low}..{high});");
        }

        var values = string.Join(',', Enumerable.Range(0, g));
        var counts = string.Join(',', Enumerable.Repeat(p, g));

        for (var l = 0; l < w; l++)
            text.AppendLine(
                $"distribute([{counts}],[{values}],[{string.Join(',', Enumerable.Range(0, n).Select(i => Name(i, l)))}]);");

        if (w < 2)
            return text.ToString();

        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            var same = string.Join(',', Enumerable.Range(0, w).Select(l => $"({Name(i, l)}=={Name(j, l)})"));
            // When every pair must meet, counting makes "at most once" exactly once.
            text.AppendLine($"sum([{same}]) {(layout.Tight ? "==" : "<=")} 1;");
        }

        foreach (var cells in layout.Different)
            text.AppendLine($"allDiff([{string.Join(',', cells.Select(Name))}]);");

        foreach (var (a, b) in layout.Same)
            text.AppendLine($"{Name(a)} == {Name(b)};");

        foreach (var table in layout.Tables)
            text.AppendLine($"allowedAssignments([{string.Join(',', table.Cells.Select(Name))}], " +
                            $"[{string.Join(',', table.Rows.Select(row => $"[{string.Join(',', row)}]"))}]);");

        return text.ToString();
    }
}
