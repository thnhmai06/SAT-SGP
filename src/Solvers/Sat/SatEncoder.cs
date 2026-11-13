using SGP.Solvers.Common;

namespace SGP.Solvers.Sat;

/// <summary>
///     Turns a layout into a formula. Week 0 is fixed, so only weeks 1 and later have variables: <c>G[i,k,t]</c> (player
///     <c>i</c> is in group <c>k</c>) and <c>M[i,j,t]</c> (players <c>i</c> and <c>j</c> share a group), the latter only
///     for
///     pairs that did not share a group in week 0.
/// </summary>
internal static class SatEncoder
{
    /// <summary>
    ///     Encodes the layout. Symmetry is broken by fixing week 0, group labels, the first group of week 1, and free group
    ///     order, and also by ordering the weeks when <paramref name="orderWeeks" /> is set.
    /// </summary>
    public static Encoded Encode(Layout layout, bool orderWeeks, bool handRules = true)
    {
        var (n, g, p, w) = (layout.Players, layout.Groups, layout.GroupSize, layout.Weeks);
        var cnf = new Cnf();
        var group = new int[w, n, g];

        // Two players of a group of p must go to p different groups next week, so p > g leaves no schedule.
        if (w >= 2 && p > g)
        {
            cnf.Add([]);

            return new Encoded(cnf, group);
        }

        var meet = new int[w, n, n];

        for (var t = 1; t < w; t++)
        {
            for (var i = 0; i < n; i++)
            for (var k = 0; k < g; k++)
                group[t, i, k] = cnf.NewVariable();

            for (var i = 0; i < n; i++)
            for (var j = i + 1; j < n; j++)
                if (!layout.MetInFirstWeek(i, j))
                    meet[t, i, j] = meet[t, j, i] = cnf.NewVariable();

            EncodeWeek(cnf, layout, group, meet, t);
        }

        EncodeMeetings(cnf, layout, meet);
        // TEMPORARY, for measuring BreakID: handRules false leaves only the fixed first week.
        if (handRules)
            BreakSymmetry(cnf, layout, group, orderWeeks);

        return new Encoded(cnf, group);
    }

    private static void EncodeWeek(Cnf cnf, Layout layout, int[,,] group, int[,,] meet, int t)
    {
        var (n, g, p) = (layout.Players, layout.Groups, layout.GroupSize);

        for (var i = 0; i < n; i++)
        {
            var own = Enumerable.Range(0, g).Select(k => group[t, i, k]).ToArray();
            cnf.Add(own);
            Cardinality.AtMost(cnf, own, 1);
        }

        for (var k = 0; k < g; k++)
            Cardinality.AtMost(cnf, Enumerable.Range(0, n).Select(i => group[t, i, k]).ToArray(), p);

        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        for (var k = 0; k < g; k++)
        {
            var (a, b) = (group[t, i, k], group[t, j, k]);

            if (layout.MetInFirstWeek(i, j))
            {
                cnf.Add([-a, -b]);
            }
            else
            {
                var m = meet[t, i, j];
                cnf.Add([-a, -b, m]);
                cnf.Add([-m, -a, b]);
                cnf.Add([-m, -b, a]);
            }
        }

        // Redundant: each player meets exactly p - 1 others, and the clauses let the solver see it early.
        for (var i = 0; i < n; i++)
            Cardinality.Exactly(cnf,
                Enumerable.Range(0, n).Where(j => j != i && !layout.MetInFirstWeek(i, j)).Select(j => meet[t, i, j])
                    .ToArray(), p - 1);
    }

    private static void EncodeMeetings(Cnf cnf, Layout layout, int[,,] meet)
    {
        var n = layout.Players;

        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            if (layout.MetInFirstWeek(i, j))
                continue;

            var weeks = Enumerable.Range(1, layout.Weeks - 1).Select(t => meet[t, i, j]).ToArray();
            Cardinality.AtMost(cnf, weeks, 1);

            // No spare meeting, so every pair must meet.
            if (layout.Spare == 0)
                cnf.Add(weeks);
        }
    }

    private static void BreakSymmetry(Cnf cnf, Layout layout, int[,,] group, bool orderWeeks)
    {
        var (n, g, p, w) = (layout.Players, layout.Groups, layout.GroupSize, layout.Weeks);

        for (var t = 1; t < w; t++)
        {
            for (var i = 0; i < layout.PinnedPlayers; i++)
                cnf.Add([group[t, i, i]]);

            // Free groups p..g-1 are ordered by their smallest player, which starts at the group number.
            for (var k = p; k < g; k++)
            for (var j = 0; j < n; j++)
            {
                if (j < k)
                    cnf.Add([-group[t, j, k]]);

                if (k + 1 < g)
                    cnf.Add([-group[t, j, k + 1], .. Enumerable.Range(0, j).Select(s => group[t, s, k])]);
            }
        }

        if (w < 2)
            return;

        var anchors = layout.Anchors;

        for (var j = 0; j < n; j++)
            cnf.Add([anchors.Contains(j) ? group[1, j, 0] : -group[1, j, 0]]);

        if (!orderWeeks)
            return;

        // Rule 5: the smallest new partner of player 0 (from p on) grows with the week, so a partner j in week t + 1
        // needs a smaller one in week t.
        for (var t = 1; t + 1 < w; t++)
        for (var j = p; j < n; j++)
            cnf.Add([-group[t + 1, j, 0], .. Enumerable.Range(p, j - p).Select(s => group[t, s, 0])]);
    }
}