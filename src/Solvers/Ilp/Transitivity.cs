using System;
using System.Collections.Generic;

namespace SGP.Solvers.Ilp;

/// <summary>A chain of three players in which the first pair and the second pair share a group but the ends do not.</summary>
/// <param name="Left">One end of the chain.</param>
/// <param name="Middle">The player both pairs share.</param>
/// <param name="Right">The other end of the chain.</param>
public readonly record struct Chain(int Left, int Middle, int Right);

/// <summary>Finds where a set of pairs sharing a group is not closed: two players with a common mate who are not mates.</summary>
public static class Transitivity
{
    /// <summary>Finds every chain of three players that breaks transitivity.</summary>
    /// <param name="players">The number of players.</param>
    /// <param name="together">Whether two different players share a group.</param>
    public static IEnumerable<Chain> Broken(int players, Func<int, int, bool> together)
    {
        for (var middle = 0; middle < players; middle++)
        for (var left = 0; left < players; left++)
        {
            if (left == middle || !together(left, middle))
                continue;

            for (var right = left + 1; right < players; right++)
                if (right != middle && together(middle, right) && !together(left, right))
                    yield return new Chain(left, middle, right);
        }
    }
}
