namespace SGP.Solvers.Sat;

/// <summary>Counting constraints over literals, encoded as clauses.</summary>
internal static class Cardinality
{
    private const int PairwiseLimit = 6;

    /// <summary>Requires at most <paramref name="k" /> of the literals to be true.</summary>
    public static void AtMost(Cnf cnf, ReadOnlySpan<int> literals, int k)
    {
        var count = literals.Length;

        if (k >= count)
            return;

        if (k < 0)
        {
            cnf.Add([]);

            return;
        }

        if (k == 0)
            foreach (var literal in literals)
                cnf.Add([-literal]);
        else if (k == 1 && count <= PairwiseLimit)
            for (var a = 0; a < count; a++)
            for (var b = a + 1; b < count; b++)
                cnf.Add([-literals[a], -literals[b]]);
        else
            switch (Environment.GetEnvironmentVariable("SGP_SAT_COUNTER"))
            {
                case "tot":
                    cnf.Add([-Totalizer(cnf, literals, k + 1)[k]]);
                    break;
                case "net":
                    var padded = new int[1 << (int)Math.Ceiling(Math.Log2(count))];
                    literals.CopyTo(padded);
                    cnf.Add([-Sort(cnf, padded)[k]]);
                    break;
                default:
                    Sequential(cnf, literals, k);
                    break;
            }
    }

    // Totalizer: unary count of x capped at cap, one direction (inputs force outputs).
    private static int[] Totalizer(Cnf cnf, ReadOnlySpan<int> x, int cap)
    {
        if (x.Length == 1)
            return [x[0]];

        var a = Totalizer(cnf, x[..(x.Length / 2)], cap);
        var b = Totalizer(cnf, x[(x.Length / 2)..], cap);
        var r = new int[Math.Min(x.Length, cap)];

        for (var i = 0; i < r.Length; i++)
            r[i] = cnf.NewVariable();

        for (var i = 0; i <= a.Length; i++)
        for (var j = 0; j <= b.Length; j++)
        {
            if (i + j == 0)
                continue;

            var clause = new List<int>();

            if (i > 0) clause.Add(-a[i - 1]);
            if (j > 0) clause.Add(-b[j - 1]);
            clause.Add(r[Math.Min(i + j, cap) - 1]);
            cnf.Add(clause.ToArray());
        }

        return r;
    }

    // Batcher odd-even merge sort, true first, one direction; literal 0 is false.
    private static int[] Sort(Cnf cnf, int[] x)
    {
        if (x.Length == 1)
            return x;

        return Merge(cnf, Sort(cnf, x[..(x.Length / 2)]), Sort(cnf, x[(x.Length / 2)..]));
    }

    private static int[] Merge(Cnf cnf, int[] a, int[] b)
    {
        var m = a.Length;

        if (m == 1)
        {
            var (hi, lo) = Compare(cnf, a[0], b[0]);

            return [hi, lo];
        }

        var v = Merge(cnf, [.. a.Where((_, i) => i % 2 == 0)], [.. b.Where((_, i) => i % 2 == 0)]);
        var w = Merge(cnf, [.. a.Where((_, i) => i % 2 == 1)], [.. b.Where((_, i) => i % 2 == 1)]);
        var c = new int[2 * m];
        c[0] = v[0];
        c[2 * m - 1] = w[m - 1];

        for (var i = 0; i < m - 1; i++)
            (c[2 * i + 1], c[2 * i + 2]) = Compare(cnf, v[i + 1], w[i]);

        return c;
    }

    private static (int Hi, int Lo) Compare(Cnf cnf, int a, int b)
    {
        if (a == 0 || b == 0)
            return (a + b, 0);

        int hi = cnf.NewVariable(), lo = cnf.NewVariable();
        cnf.Add([-a, hi]);
        cnf.Add([-b, hi]);
        cnf.Add([-a, -b, lo]);

        return (hi, lo);
    }

    /// <summary>Requires at least <paramref name="k" /> of the literals to be true.</summary>
    public static void AtLeast(Cnf cnf, ReadOnlySpan<int> literals, int k)
    {
        if (k <= 0)
            return;

        if (k == 1)
        {
            cnf.Add(literals);

            return;
        }

        var negated = new int[literals.Length];

        for (var i = 0; i < negated.Length; i++)
            negated[i] = -literals[i];

        AtMost(cnf, negated, literals.Length - k);
    }

    /// <summary>Requires exactly <paramref name="k" /> of the literals to be true.</summary>
    public static void Exactly(Cnf cnf, ReadOnlySpan<int> literals, int k)
    {
        AtMost(cnf, literals, k);
        AtLeast(cnf, literals, k);
    }

    // Sinz's sequential counter: s[i, j] is forced true once more than j of the first i + 1 literals are true.
    private static void Sequential(Cnf cnf, ReadOnlySpan<int> x, int k)
    {
        var n = x.Length;
        var s = new int[n - 1, k];

        for (var i = 0; i < n - 1; i++)
        for (var j = 0; j < k; j++)
            s[i, j] = cnf.NewVariable();

        cnf.Add([-x[0], s[0, 0]]);

        for (var j = 1; j < k; j++)
            cnf.Add([-s[0, j]]);

        for (var i = 1; i < n - 1; i++)
        {
            cnf.Add([-x[i], s[i, 0]]);
            cnf.Add([-s[i - 1, 0], s[i, 0]]);

            for (var j = 1; j < k; j++)
            {
                cnf.Add([-x[i], -s[i - 1, j - 1], s[i, j]]);
                cnf.Add([-s[i - 1, j], s[i, j]]);
            }

            cnf.Add([-x[i], -s[i - 1, k - 1]]);
        }

        cnf.Add([-x[n - 1], -s[n - 2, k - 1]]);
    }
}