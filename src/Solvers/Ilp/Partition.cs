using System;
using System.Collections.Generic;
using System.Linq;

namespace SGP.Solvers.Ilp;

/// <summary>Turns "who shares a group with whom" into group numbers.</summary>
public static class Partition
{
    /// <summary>
    ///     Groups players that are connected through <paramref name="together" />, numbering groups by their smallest
    ///     player.
    /// </summary>
    /// <param name="players">The number of players.</param>
    /// <param name="groupSize">The size every group must have.</param>
    /// <param name="together">Whether two different players share a group.</param>
    /// <returns>The group of every player, or <see langword="null" /> when some group does not have the given size.</returns>
    public static int[]? Of(int players, int groupSize, Func<int, int, bool> together)
    {
        var group = Enumerable.Repeat(-1, players).ToArray();
        var count = 0;

        for (var start = 0; start < players; start++)
        {
            if (group[start] >= 0)
                continue;

            var size = 0;
            var open = new Stack<int>([start]);
            group[start] = count;

            while (open.TryPop(out var player))
            {
                size++;

                for (var other = 0; other < players; other++)
                {
                    if (group[other] >= 0 || !together(player, other))
                        continue;

                    group[other] = count;
                    open.Push(other);
                }
            }

            if (size != groupSize)
                return null;

            count++;
        }

        return group;
    }
}
