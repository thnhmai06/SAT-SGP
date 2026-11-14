namespace SGP.Solvers.Sat;

/// <summary>
///     The New Sequential Counter of Kieu, Nguyen and To, clauses (2) to (9): exactly <c>p</c> of <c>n</c> literals are
///     true. <c>R[i, j]</c> says at least <c>j + 1</c> of the first <c>i + 1</c> literals are true; it exists for
///     <c>i &lt; n - 1</c> and <c>j &lt; min(i + 1, p)</c>.
/// </summary>
internal static class Counter
{
    /// <summary>Requires exactly <paramref name="p" /> of the literals to be true, with <c>1 &lt;= p &lt; n</c>.</summary>
    public static void Exactly(Cnf cnf, int[] x, int p)
    {
        var n = x.Length;

        if (p < 1 || p >= n)
            throw new ArgumentOutOfRangeException(nameof(p), p, "The counter needs 1 <= p < n.");

        // The paper counts from 1: R(i, j) is R[i - 1, j - 1] and X(i) is x[i - 1].
        var r = new int[n - 1, p];

        for (var i = 1; i <= n - 1; i++)
        for (var j = 1; j <= Math.Min(i, p); j++)
            r[i - 1, j - 1] = cnf.NewVariable();

        int R(int i, int j) => r[i - 1, j - 1];
        int X(int i) => x[i - 1];

        for (var i = 1; i <= n - 1; i++)
            cnf.Add([-X(i), R(i, 1)]); // (2)

        for (var i = 1; i <= p; i++)
            cnf.Add([X(i), -R(i, i)]); // (3)

        for (var i = 2; i <= n - 1; i++)
        {
            for (var j = 1; j <= Math.Min(i - 1, p); j++)
                cnf.Add([-R(i - 1, j), R(i, j)]); // (4)

            for (var j = 2; j <= Math.Min(i, p); j++)
                cnf.Add([-X(i), -R(i - 1, j - 1), R(i, j)]); // (5)

            for (var j = 1; j <= Math.Min(i - 1, p); j++)
                cnf.Add([X(i), R(i - 1, j), -R(i, j)]); // (6)

            for (var j = 2; j <= Math.Min(i, p); j++)
                cnf.Add([R(i - 1, j - 1), -R(i, j)]); // (7)
        }

        // (8): R(n-1, p) or (X(n) and R(n-1, p-1)), where R(n-1, 0) is true.
        cnf.Add([R(n - 1, p), X(n)]);

        if (p > 1)
            cnf.Add([R(n - 1, p), R(n - 1, p - 1)]);

        for (var i = p + 1; i <= n; i++)
            cnf.Add([-X(i), -R(i - 1, p)]); // (9)
    }
}
