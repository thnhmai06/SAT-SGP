using SGP.Domain;

namespace SGP.Solvers.Common;

/// <summary>Turns the group numbers a model produced into a schedule.</summary>
public static class Schedule
{
    /// <summary>Builds the rounds of a schedule: per round, per group, the player numbers.</summary>
    /// <param name="layout">The instance the schedule is for.</param>
    /// <param name="groupOf">Per week, the group number of every player. Week 0 is included.</param>
    public static int[][][] Rounds(Layout layout, IReadOnlyList<int[]> groupOf)
    {
        return
        [
            .. groupOf.Select(week => Enumerable.Range(0, layout.Groups)
                .Select(group => Enumerable.Range(0, layout.Players).Where(player => week[player] == group).ToArray())
                .ToArray())
        ];
    }

    /// <summary>Makes a match of new players from rounds of player numbers.</summary>
    public static Match ToMatch(IReadOnlyList<int[][]> rounds)
    {
        var players = Enumerable.Range(0, rounds[0].Sum(group => group.Length)).Select(_ => new Player()).ToArray();

        return new Match(rounds.Select(round =>
            new Round(round.Select(group => new Group(group.Select(player => players[player]))))));
    }
}
