using SGP.Domain;

namespace SGP.Solvers.Common;

/// <summary>A player in a week, the place of one group variable.</summary>
/// <param name="Week">The week, from 0.</param>
/// <param name="Player">The player, from 0.</param>
public readonly record struct Cell(int Week, int Player);

/// <summary>
///     A table constraint: the groups of <see cref="Cells" />, in order, are one of the <see cref="Rows" />. The rows
///     differ in their first value, so the group of the first cell picks the row.
/// </summary>
public sealed record Table(IReadOnlyList<Cell> Cells, IReadOnlyList<int[]> Rows);

/// <summary>
///     The numbers and the placements every model of an instance shares, after Kieu, Nguyen and To. Players, groups
///     and weeks are counted from 0. Week 0 is the groups of consecutive players <c>{0..p-1} {p..2p-1} ...</c>
///     (SB1), and from week 1 on player <c>i &lt; min(g, p)</c> is in group <c>i</c> (SB2). Instances
///     <c>p-p-(p+1)</c> add the constraints of Liu, Löffler and Hofstedt for their family.
/// </summary>
public sealed class Layout
{
    private readonly List<Cell[]> _different = [];
    private readonly int?[,] _fixed;
    private readonly List<(Cell, Cell)> _same = [];
    private readonly List<Table> _tables = [];

    /// <summary>Reads the numbers of an instance and works out its placements.</summary>
    public Layout(Instance instance)
    {
        Instance = instance;
        _fixed = new int?[Weeks, Players];

        for (var l = 0; l < Weeks; l++)
        for (var i = 0; i < Players; i++)
            _fixed[l, i] = l == 0 ? i / GroupSize : i < Math.Min(Groups, GroupSize) ? i : null;

        if (!Complete)
            return;

        var s = GroupSize;

        for (var j = s; j < Players; j++)
        {
            _fixed[1, j] = j % s; // C9
            _different.Add([.. Enumerable.Range(1, Weeks - 1).Select(l => new Cell(l, j))]); // C8
        }

        if (s == 8)
            AddEven();
        else if (s == 9)
            AddNine();
        else if (s >= 11 && IsPrime(s))
            AddPrime();
    }

    /// <summary>The instance described.</summary>
    public Instance Instance { get; }

    /// <summary>The number of players.</summary>
    public int Players => Instance.Players;

    /// <summary>The number of groups per week.</summary>
    public int Groups => Instance.Groups;

    /// <summary>The number of players per group.</summary>
    public int GroupSize => Instance.GroupSize;

    /// <summary>The number of weeks.</summary>
    public int Weeks => Instance.Weeks;

    /// <summary>
    ///     Whether the instance is <c>p-p-(p+1)</c>, where every pair meets exactly once and the constraints of Liu, Löffler
    ///     and Hofstedt apply.
    /// </summary>
    public bool Complete => Groups == GroupSize && Weeks == GroupSize + 1;

    /// <summary>
    ///     Whether the placements include constraints that are only conjectured to keep a schedule. A model with them
    ///     that has no schedule proves nothing about the instance.
    /// </summary>
    public bool Conjectural { get; private set; }

    /// <summary>The sets of cells whose groups differ from each other.</summary>
    public IReadOnlyList<Cell[]> Different => _different;

    /// <summary>The pairs of cells that have the same group.</summary>
    public IReadOnlyList<(Cell A, Cell B)> Same => _same;

    /// <summary>The table constraints.</summary>
    public IReadOnlyList<Table> Tables => _tables;

    /// <summary>Gets the group a player is fixed to in a week, or <see langword="null" /> when the model chooses it.</summary>
    public int? Fixed(int week, int player)
    {
        return _fixed[week, player];
    }

    /// <summary>The first week as the group of every player.</summary>
    public int[] FirstWeek()
    {
        var size = GroupSize;

        return [.. Enumerable.Range(0, Players).Select(player => player / size)];
    }

    // 8-8-9, conjectured from 4-4-5: GS_2 has group 0 on its main diagonal (C15), and the main diagonal of every later
    // block of players has distinct groups (C16).
    private void AddEven()
    {
        var s = GroupSize;
        Conjectural = true;

        for (var r = 0; r < s; r++)
            _fixed[1 + r, s + r] = 0;

        for (var b = 2; b < s; b++)
            _different.Add([.. Enumerable.Range(0, s).Select(r => new Cell(1 + r, b * s + r))]);
    }

    // 9-9-10: GS_2 is symmetric (C10, read as the transpose it describes; the printed indices are off by one), its main
    // diagonal has distinct groups (C11), its week 2 is fixed to [2, s, 1, 3, ..., s-1] counted from 1, and players who
    // met in week 1 are apart afterwards (C12).
    private void AddNine()
    {
        var s = GroupSize;
        Conjectural = true;

        for (var r = 0; r < s; r++)
        for (var c = r + 1; c < s; c++)
            _same.Add((new Cell(1 + r, s + c), new Cell(1 + c, s + r)));

        _different.Add([.. Enumerable.Range(0, s).Select(r => new Cell(1 + r, s + r))]);

        int[] second = [1, s - 1, 0, .. Enumerable.Range(2, s - 3)];

        for (var c = 0; c < s; c++)
            _fixed[2, s + c] = second[c];

        for (var l = 2; l < Weeks; l++)
        for (var r = 0; r < s; r++)
            _different.Add([.. Enumerable.Range(1, s - 1).Select(b => new Cell(l, b * s + r))]);
    }

    // Prime p from 11: GS_2 is the one square of Liu's pattern, and in every week from 2 on each later block of players
    // takes one of the rows of GS_2 for those weeks (C13, C14).
    private void AddPrime()
    {
        var s = GroupSize;
        var square = Square.Liu(s);
        Conjectural = true;

        for (var r = 0; r < s; r++)
        for (var c = 0; c < s; c++)
            _fixed[1 + r, s + c] = square[r][c];

        IReadOnlyList<int[]> rows = [.. square.Skip(1)];

        for (var l = 2; l < Weeks; l++)
        for (var b = 2; b < s; b++)
            _tables.Add(new Table([.. Enumerable.Range(0, s).Select(c => new Cell(l, b * s + c))], rows));
    }

    private static bool IsPrime(int n)
    {
        return n >= 2 && Enumerable.Range(2, Math.Max(0, (int)Math.Sqrt(n) - 1)).All(d => n % d != 0);
    }
}
