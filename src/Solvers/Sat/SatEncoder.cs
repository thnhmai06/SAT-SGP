using SGP.Solvers.Common;

namespace SGP.Solvers.Sat;

/// <summary>
///     Turns a layout into the NSE formula of Kieu, Nguyen and To: <c>G[l,i,k]</c> says player <c>i</c> is in group
///     <c>k</c> in week <c>l</c>, with clauses (1) to (12) of the paper in that order, then the constraints of Liu,
///     Löffler and Hofstedt on <c>p-p-(p+1)</c>.
/// </summary>
internal static class SatEncoder
{
    /// <summary>Encodes the layout.</summary>
    public static Encoded Encode(Layout layout)
    {
        var (n, g, w) = (layout.Players, layout.Groups, layout.Weeks);
        var cnf = new Cnf();
        var group = new int[w, n, g];

        for (var l = 0; l < w; l++)
        for (var i = 0; i < n; i++)
        for (var k = 0; k < g; k++)
            group[l, i, k] = cnf.NewVariable();

        AddAssignment(cnf, layout, group);

        // Week 0 is fixed whole by (11), so counting it would add variables and nothing else. One group holds everyone.
        if (g > 1)
            for (var l = 1; l < w; l++)
            for (var k = 0; k < g; k++)
                Counter.Exactly(cnf, [.. Enumerable.Range(0, n).Select(i => group[l, i, k])], layout.GroupSize);

        AddPairings(cnf, layout, group);
        AddFixed(cnf, layout, group);
        AddShared(cnf, layout, group);

        return new Encoded(cnf, group);
    }

    // (1): each player is in exactly one group each week, as at least one and pairwise at most one.
    private static void AddAssignment(Cnf cnf, Layout layout, int[,,] group)
    {
        var g = layout.Groups;

        for (var l = 0; l < layout.Weeks; l++)
        for (var i = 0; i < layout.Players; i++)
        {
            cnf.Add([.. Enumerable.Range(0, g).Select(k => group[l, i, k])]);

            for (var a = 0; a < g; a++)
            for (var b = a + 1; b < g; b++)
                cnf.Add([-group[l, i, a], -group[l, i, b]]);
        }
    }

    // (10): two players share a group in at most one week. A clause a fixed placement already satisfies is left out,
    // and a literal it falsifies is dropped, which keeps the same models with far fewer clauses.
    private static void AddPairings(Cnf cnf, Layout layout, int[,,] group)
    {
        var (n, g, w) = (layout.Players, layout.Groups, layout.Weeks);
        var clause = new List<int>(4);

        for (var l = 0; l < w; l++)
        for (var m = l + 1; m < w; m++)
        for (var k = 0; k < g; k++)
        for (var q = 0; q < g; q++)
        for (var i = 0; i < n; i++)
        {
            if (Placed(layout, l, i, k) is false || Placed(layout, m, i, q) is false)
                continue;

            for (var j = i + 1; j < n; j++)
            {
                if (Placed(layout, l, j, k) is false || Placed(layout, m, j, q) is false)
                    continue;

                clause.Clear();
                AddUnlessTrue(clause, layout, group, l, i, k);
                AddUnlessTrue(clause, layout, group, l, j, k);
                AddUnlessTrue(clause, layout, group, m, i, q);
                AddUnlessTrue(clause, layout, group, m, j, q);
                cnf.Add([.. clause]);
            }
        }
    }

    // (11), (12) and any other fixed placement, as unit clauses.
    private static void AddFixed(Cnf cnf, Layout layout, int[,,] group)
    {
        for (var l = 0; l < layout.Weeks; l++)
        for (var i = 0; i < layout.Players; i++)
            if (layout.Fixed(l, i) is { } k)
                cnf.Add([group[l, i, k]]);
    }

    // The constraints the layout shares: cells in different groups, cells in the same group, and table rows. A table
    // row is picked by the group of its first cell, which then fixes the other cells.
    private static void AddShared(Cnf cnf, Layout layout, int[,,] group)
    {
        var g = layout.Groups;

        foreach (var cells in layout.Different)
            for (var a = 0; a < cells.Length; a++)
            for (var b = a + 1; b < cells.Length; b++)
            for (var k = 0; k < g; k++)
                cnf.Add([-Var(group, cells[a], k), -Var(group, cells[b], k)]);

        foreach (var (a, b) in layout.Same)
            for (var k = 0; k < g; k++)
            {
                cnf.Add([-Var(group, a, k), Var(group, b, k)]);
                cnf.Add([Var(group, a, k), -Var(group, b, k)]);
            }

        foreach (var table in layout.Tables)
        {
            var first = table.Cells[0];
            cnf.Add([.. table.Rows.Select(row => Var(group, first, row[0]))]);

            foreach (var row in table.Rows)
                for (var c = 1; c < table.Cells.Count; c++)
                    cnf.Add([-Var(group, first, row[0]), Var(group, table.Cells[c], row[c])]);
        }
    }

    private static int Var(int[,,] group, Cell cell, int k)
    {
        return group[cell.Week, cell.Player, k];
    }

    // Whether a fixed placement decides G[l,i,k], or null when the solver chooses it.
    private static bool? Placed(Layout layout, int l, int i, int k)
    {
        return layout.Fixed(l, i) is { } fixedGroup ? fixedGroup == k : null;
    }

    private static void AddUnlessTrue(List<int> clause, Layout layout, int[,,] group, int l, int i, int k)
    {
        if (Placed(layout, l, i, k) is not true)
            clause.Add(-group[l, i, k]);
    }
}
