using System.Collections.Immutable;

namespace SGP.Domain;

/// <summary>
///     A complete schedule of rounds that solves a social golfer problem instance: every round has the same
///     players, every group has the same size, and no pair of players meets more than once.
/// </summary>
/// <remarks>Rounds are played in order, so two matches are equal only when they have the same rounds in the same order.</remarks>
public sealed class Match : IEquatable<Match>
{
    /// <summary>Creates a match from the given rounds.</summary>
    /// <param name="rounds">The rounds of the match in play order; the match keeps its own copy.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="rounds" /> is <see langword="null" /> or contains
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="rounds" /> is empty.</exception>
    /// <remarks>
    ///     The rules of the problem are not checked here, so a schedule that breaks them, for example the best one an
    ///     optimizer found in time, can still be held. Use <see cref="Validate" /> to check them.
    /// </remarks>
    public Match(IEnumerable<Round> rounds)
    {
        ArgumentNullException.ThrowIfNull(rounds);

        var copy = rounds.ToImmutableArray();

        if (copy.Contains(null!))
            throw new ArgumentNullException(nameof(rounds), "Rounds cannot contain null.");

        if (copy.IsEmpty)
            throw new ArgumentException("Match cannot be empty.", nameof(rounds));

        Rounds = copy;
    }

    /// <summary>The rounds of the match in play order.</summary>
    public IReadOnlyList<Round> Rounds { get; }

    /// <summary>
    ///     Checks the rules of the problem: every round has the same players, every group has the same size, and no pair
    ///     of players meets more than once.
    /// </summary>
    public bool Validate()
    {
        // The first round sets the players and the group size every other round must follow.
        var players = Rounds[0].Groups.SelectMany(group => group.Players).ToHashSet();
        var groupSize = Rounds[0].Groups.First().Players.Count;
        var pairings = new HashSet<(Guid, Guid)>();

        foreach (var round in Rounds)
        {
            if (round.Groups.Any(group => group.Players.Count != groupSize) ||
                !players.SetEquals(round.Groups.SelectMany(group => group.Players)))
                return false;

            foreach (var ids in round.Groups.Select(group =>
                         group.Players.Select(player => player.Id).Order().ToArray()))
                for (var i = 0; i < ids.Length; i++)
                for (var j = i + 1; j < ids.Length; j++)
                    if (!pairings.Add((ids[i], ids[j])))
                        return false;
        }

        return true;
    }

    /// <summary>Checks whether another match has the same rounds in the same order.</summary>
    public bool Equals(Match? other)
    {
        return other is not null && Rounds.SequenceEqual(other.Rounds);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return Equals(obj as Match);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (var round in Rounds)
            hash.Add(round);

        return hash.ToHashCode();
    }
}