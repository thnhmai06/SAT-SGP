namespace SGP.Domain;

/// <summary>
///     A social golfer problem instance: <see cref="Groups" /> groups of <see cref="GroupSize" /> players, played for
///     <see cref="Weeks" /> weeks.
/// </summary>
public readonly record struct Instance
{
    /// <summary>Creates an instance.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Fewer than 1 group, fewer than 2 players per group, or fewer than 1 week.</exception>
    public Instance(int groups, int groupSize, int weeks)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(groups, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(groupSize, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(weeks, 1);

        Groups = groups;
        GroupSize = groupSize;
        Weeks = weeks;
    }

    /// <summary>The number of groups per week.</summary>
    public int Groups { get; }

    /// <summary>The number of players in each group.</summary>
    public int GroupSize { get; }

    /// <summary>The number of weeks played.</summary>
    public int Weeks { get; }

    /// <summary>The total number of players.</summary>
    public int Players => Groups * GroupSize;

    /// <summary>
    ///     The largest number of weeks that can have a schedule: every player meets at most <c>Players - 1</c> others,
    ///     <c>GroupSize - 1</c> per week.
    /// </summary>
    public int MaxWeeks => (Players - 1) / (GroupSize - 1);

    /// <summary>Gets the same groups and group size played for another number of weeks.</summary>
    public Instance WithWeeks(int weeks)
    {
        return new Instance(Groups, GroupSize, weeks);
    }
}