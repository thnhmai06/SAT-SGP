using System.Collections.Immutable;

namespace SGP.Domain;

/// <summary>A group of players seated together during one <see cref="Round" />.</summary>
public sealed class Group : IEquatable<Group>
{
    /// <summary>Creates a group from the given players.</summary>
    /// <param name="players">The players in the group; the group keeps its own copy.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="players" /> is <see langword="null" /> or contains
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="players" /> is empty.</exception>
    public Group(IEnumerable<Player> players)
    {
        ArgumentNullException.ThrowIfNull(players);

        var copy = players.ToImmutableHashSet();

        if (copy.Contains(null!))
            throw new ArgumentNullException(nameof(players), "Players cannot contain null.");

        if (copy.IsEmpty)
            throw new ArgumentException("Group cannot be empty.", nameof(players));

        Players = copy;
    }

    /// <summary>The players in the group.</summary>
    public IReadOnlySet<Player> Players { get; }

    /// <summary>Checks whether another group has the same players.</summary>
    public bool Equals(Group? other)
    {
        return other is not null && Players.SetEquals(other.Players);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return Equals(obj as Group);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return Players.Aggregate(0, (hash, player) => hash ^ HashCode.Combine(player));
    }
}