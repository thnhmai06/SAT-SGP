using System;
using System.Linq;
using System.Text;
using SGP.Solvers.Common;

namespace SGP.Solvers.Cp;

/// <summary>
///     Writes an instance as a CP Optimizer model. Week 0 is fixed, so only weeks 1 and later have variables
///     <c>X{player}_{week}</c>, the group of a player.
/// </summary>
public static class CpoWriter
{
    /// <summary>Gets the name of the variable holding the group of a player in a week.</summary>
    public static string Name(int player, int week)
    {
        return $"X{player}_{week}";
    }

    /// <summary>Writes the model of an instance with at least two weeks.</summary>
    public static string Write(Layout layout)
    {
        var (n, g, p, w) = (layout.Players, layout.Groups, layout.GroupSize, layout.Weeks);
        var text = new StringBuilder();

        // Free groups are p..g-1; the other groups are fixed by the pinned players.
        for (var t = 1; t < w; t++)
        for (var j = 0; j < n; j++)
        {
            var (low, high) = Domain(layout, j, t);
            text.AppendLine($"{Name(j, t)} = intVar({low}..{high});");
        }

        var values = string.Join(',', Enumerable.Range(0, g));
        var counts = string.Join(',', Enumerable.Repeat(p, g));

        for (var t = 1; t < w; t++)
        {
            text.AppendLine($"distribute([{counts}],[{values}],[{string.Join(',', Enumerable.Range(0, n).Select(j => Name(j, t)))}]);");

            for (var group = 0; group < g; group++)
                text.AppendLine($"allDiff([{string.Join(',', Enumerable.Range(group * p, p).Select(j => Name(j, t)))}]);");

            if (g > p)
                FreeGroups(text, layout, t);
        }

        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            if (layout.MetInFirstWeek(i, j))
                continue;

            var same = string.Join(',', Enumerable.Range(1, w - 1).Select(t => $"({Name(i, t)}=={Name(j, t)})"));
            text.AppendLine($"sum([{same}]) {(layout.Spare == 0 ? "==" : "<=")} 1;");
        }

        OrderWeeks(text, layout);

        return text.ToString();
    }

    private static (int Low, int High) Domain(Layout layout, int player, int week)
    {
        if (player < layout.PinnedPlayers)
            return (player, player);

        if (week == 1 && layout.Groups >= layout.GroupSize)
            return layout.Anchors.Contains(player) ? (0, 0) : (1, Math.Max(1, Cap(layout, player)));

        return (0, Cap(layout, player));
    }

    private static int Cap(Layout layout, int player)
    {
        return Math.Min(layout.Groups - 1, Math.Max(layout.GroupSize - 1, player));
    }

    // Group k+1 is used only after group k, reading players from 0: a player joins at most one group past the
    // largest group used by the players before them.
    private static void FreeGroups(StringBuilder text, Layout layout, int week)
    {
        string? before = null;

        for (var j = layout.PinnedPlayers; j < layout.Players; j++)
        {
            var bound = before is null ? $"{layout.GroupSize}" : $"{before}+1";
            text.AppendLine($"{CpoWriter.Name(j, week)} <= {bound};");

            if (j == layout.Players - 1)
                break;

            var largest = $"M{j}_{week}";
            text.AppendLine($"{largest} = intVar({layout.GroupSize - 1}..{layout.Groups - 1});");
            text.AppendLine($"{largest} == max([{before ?? $"{layout.GroupSize - 1}"},{Name(j, week)}]);");
            before = largest;
        }
    }

    // Rule 5: the smallest partner of player 0 beyond week 0's group rises week by week, so a partner in week t+1
    // needs a smaller partner in week t.
    private static void OrderWeeks(StringBuilder text, Layout layout)
    {
        var (n, p, w) = (layout.Players, layout.GroupSize, layout.Weeks);

        for (var t = 1; t < w - 1; t++)
        for (var j = p; j < n; j++)
        {
            var smaller = Enumerable.Range(p, j - p).Select(k => $"({Name(k, t)}==0)").ToArray();
            text.AppendLine(smaller.Length == 0
                ? $"{Name(j, t + 1)} != 0;"
                : $"({Name(j, t + 1)}==0) <= ({string.Join("||", smaller)});");
        }
    }
}
