namespace SGP.Solvers.Common;

/// <summary>The square GS_2 that Liu, Löffler and Hofstedt fix for <c>p-p-(p+1)</c> with prime <c>p</c>.</summary>
internal static class Square
{
    /// <summary>
    ///     Finds the symmetric Latin square of groups, counted from 0, with distinct groups on its main diagonal, whose
    ///     row 0 is <c>[1, ..., s]</c>, row 1 is <c>[2, s, 1, 3, ..., s-1]</c>, and whose row <c>s-1-k</c> from column
    ///     <c>2+k</c> is the start of <c>[2, 1, 3, ..., s-2]</c> (all counted from 1), as Liu's separate model does.
    /// </summary>
    /// <exception cref="InvalidOperationException">No such square exists.</exception>
    public static int[][] Liu(int s)
    {
        var cells = new int[s, s];

        for (var r = 0; r < s; r++)
        for (var c = 0; c < s; c++)
            cells[r, c] = -1;

        int[] second = [1, s - 1, 0, .. Enumerable.Range(2, s - 3)];
        int[] stair = [1, 0, .. Enumerable.Range(2, s - 4)];

        for (var c = 0; c < s; c++)
        {
            Put(cells, 0, c, c);
            Put(cells, 1, c, second[c]);
        }

        for (var k = 0; k <= s - 3; k++)
        for (var m = 0; m < s - 2 - k; m++)
            Put(cells, s - 1 - k, 2 + k + m, stair[m]);

        return Fill(cells, s, 0)
            ? [.. Enumerable.Range(0, s).Select(r => Enumerable.Range(0, s).Select(c => cells[r, c]).ToArray())]
            : throw new InvalidOperationException($"No square of Liu's pattern for {s}.");
    }

    private static void Put(int[,] cells, int r, int c, int value)
    {
        cells[r, c] = cells[c, r] = value;
    }

    // Fills the free cells of the upper triangle in order, keeping rows, columns and the diagonal distinct.
    private static bool Fill(int[,] cells, int s, int index)
    {
        if (index == s * s)
            return Valid(cells, s);

        var (r, c) = (index / s, index % s);

        if (c < r || cells[r, c] >= 0)
            return Fill(cells, s, index + 1);

        for (var value = 0; value < s; value++)
        {
            if (!Fits(cells, s, r, c, value))
                continue;

            Put(cells, r, c, value);

            if (Fill(cells, s, index + 1))
                return true;

            Put(cells, r, c, -1);
        }

        return false;
    }

    private static bool Fits(int[,] cells, int s, int r, int c, int value)
    {
        for (var x = 0; x < s; x++)
            if (cells[r, x] == value || cells[x, c] == value || cells[c, x] == value || cells[x, r] == value)
                return false;

        return r != c || Enumerable.Range(0, s).All(d => cells[d, d] != value);
    }

    private static bool Valid(int[,] cells, int s)
    {
        var rows = Enumerable.Range(0, s).All(r => Enumerable.Range(0, s).Select(c => cells[r, c]).Distinct().Count() == s);
        var columns = Enumerable.Range(0, s).All(c => Enumerable.Range(0, s).Select(r => cells[r, c]).Distinct().Count() == s);
        var diagonal = Enumerable.Range(0, s).Select(d => cells[d, d]).Distinct().Count() == s;

        return rows && columns && diagonal;
    }
}
