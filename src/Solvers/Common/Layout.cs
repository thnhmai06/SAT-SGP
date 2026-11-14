using SGP.Domain;

namespace SGP.Solvers.Common;

/// <summary>
///     The numbers and the fixed placements every model of an instance shares, after Kieu, Nguyen and To. Players,
///     groups and weeks are counted from 0. Week 0 is the groups of consecutive players <c>{0..p-1} {p..2p-1} ...</c>
///     (SB1), and from week 1 on player <c>i &lt; min(g, p)</c> is in group <c>i</c> (SB2).
/// </summary>
public readonly record struct Layout
{
    /// <summary>Reads the numbers of an instance.</summary>
    public Layout(Instance instance)
    {
        Instance = instance;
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
    ///     Whether the placements include constraints that are only conjectured to keep a schedule. A model with them
    ///     that has no schedule proves nothing about the instance.
    /// </summary>
    public bool Conjectural => false;

    /// <summary>
    ///     Whether the instance is <c>p-p-(p+1)</c>, where every pair meets exactly once and the constraints of Liu, Löffler
    ///     and Hofstedt apply.
    /// </summary>
    public bool Complete => Groups == GroupSize && Weeks == GroupSize + 1;

    /// <summary>Gets the group a player is fixed to in a week, or <see langword="null" /> when the model chooses it.</summary>
    public int? Fixed(int week, int player)
    {
        if (week == 0)
            return player / GroupSize;

        if (player < Math.Min(Groups, GroupSize))
            return player;

        // Liu C9: in week 1 of p-p-(p+1), player j is in group j mod p.
        return Complete && week == 1 ? player % GroupSize : null;
    }

    /// <summary>
    ///     Checks whether a player is in a different group every week from week 1 on (Liu C8). It holds for every player
    ///     from <c>p</c> on in <c>p-p-(p+1)</c>, who must meet each of the players fixed to groups <c>0..p-1</c> once.
    /// </summary>
    public bool Distinct(int player)
    {
        return Complete && player >= GroupSize;
    }

    /// <summary>The first week as the group of every player.</summary>
    public int[] FirstWeek()
    {
        var size = GroupSize;

        return [.. Enumerable.Range(0, Players).Select(player => player / size)];
    }
}
