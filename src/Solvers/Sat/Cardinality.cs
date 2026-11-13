using System;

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
        {
            foreach (var literal in literals)
                cnf.Add([-literal]);
        }
        else if (k == 1 && count <= PairwiseLimit)
        {
            for (var a = 0; a < count; a++)
            for (var b = a + 1; b < count; b++)
                cnf.Add([-literals[a], -literals[b]]);
        }
        else
        {
            Sequential(cnf, literals, k);
        }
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
