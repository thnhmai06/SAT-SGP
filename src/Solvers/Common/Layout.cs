using SGP.Domain;

namespace SGP.Solvers.Common;

/// <summary>
///     The numbers every model of an instance shares. Players, groups and weeks are counted from 0, and week 0 is
///     fixed as the groups of consecutive players: <c>{0..p-1} {p..2p-1} ...</c>.
/// </summary>
public readonly record struct Layout
{
    /// <summary>
    ///     The largest <see cref="Spare" /> for which a model also orders the weeks (symmetry rule 5). Ordering the weeks
    ///     helps prove that a tight instance has no schedule, but can hide schedules from a search on a loose one.
    /// </summary>
    public const int OrderWeeksUpToSpare = 1;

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
    ///     The spare meetings: <c>(Players - 1) - Weeks * (GroupSize - 1)</c>, how many players each player never meets. It
    ///     is negative when the weeks exceed the counting bound.
    /// </summary>
    public int Spare => Players - 1 - Weeks * (GroupSize - 1);

    /// <summary>Checks whether a model should order the weeks.</summary>
    public bool OrderWeeks => Spare <= OrderWeeksUpToSpare;

    /// <summary>
    ///     The players who make up the first group of week 1: the first player of each of the first <c>GroupSize</c> groups
    ///     of week 0, which are <c>0, p, 2p, ...</c>. Only meaningful when there are at least as many groups as players
    ///     per group.
    /// </summary>
    public IReadOnlyList<int> Anchors
    {
        get
        {
            var size = GroupSize;

            return [.. Enumerable.Range(0, size).Select(k => k * size)];
        }
    }

    /// <summary>The count of players who are placed in the group of their own number after week 0: <c>min(g, p)</c>.</summary>
    public int PinnedPlayers => Math.Min(Groups, GroupSize);

    /// <summary>Gets the group of a player in week 0.</summary>
    public int FirstWeekGroup(int player)
    {
        return player / GroupSize;
    }

    /// <summary>Checks whether two different players share a group in week 0, so they may never meet again.</summary>
    public bool MetInFirstWeek(int a, int b)
    {
        return FirstWeekGroup(a) == FirstWeekGroup(b);
    }

    /// <summary>The first week as the group of every player.</summary>
    public int[] FirstWeek()
    {
        var size = GroupSize;

        return [.. Enumerable.Range(0, Players).Select(player => player / size)];
    }
}