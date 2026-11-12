using SGP.Domain;

namespace SGP.Evaluation.Benchmark;

/// <summary>Checks a schedule against the rules of the problem.</summary>
public static class SolutionValidator
{
    /// <summary>Finds the first rule a schedule breaks.</summary>
    /// <param name="instance">The instance the schedule claims to solve.</param>
    /// <param name="rounds">The schedule: per round, per group, the player ids.</param>
    /// <returns>A description of the broken rule, or <see langword="null" /> when the schedule is valid.</returns>
    public static string? Check(Instance instance, IReadOnlyList<int[][]> rounds)
    {
        if (rounds.Count != instance.Weeks)
            return $"Expected {instance.Weeks} rounds, got {rounds.Count}.";

        var met = new HashSet<(int, int)>();

        for (var r = 0; r < rounds.Count; r++)
        {
            var groups = rounds[r];

            if (groups.Length != instance.Groups)
                return $"Round {r}: expected {instance.Groups} groups, got {groups.Length}.";

            var seen = new bool[instance.Players];

            foreach (var group in groups)
            {
                if (group.Length != instance.GroupSize)
                    return $"Round {r}: a group has {group.Length} players, expected {instance.GroupSize}.";

                foreach (var id in group)
                {
                    if (id < 0 || id >= instance.Players)
                        return $"Round {r}: player id {id} is out of range.";

                    if (seen[id])
                        return $"Round {r}: player {id} appears twice.";

                    seen[id] = true;
                }

                for (var i = 0; i < group.Length; i++)
                for (var j = i + 1; j < group.Length; j++)
                    if (!met.Add((Math.Min(group[i], group[j]), Math.Max(group[i], group[j]))))
                        return $"Round {r}: players {group[i]} and {group[j]} already met.";
            }
        }

        return null;
    }
}