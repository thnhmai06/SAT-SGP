using System.Collections.Immutable;

namespace SGP.Domain;

/// <summary>
///     One round of a <see cref="Match" />, in which players are divided into groups of equal size and
///     each player joins exactly one group.
/// </summary>
public sealed class Round : IEquatable<Round>
{
    /// <summary>Creates a round from the given groups.</summary>
    /// <param name="groups">The groups played in this round; the round keeps its own copy.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="groups" /> is <see langword="null" /> or contains
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="groups" /> is empty, the groups differ in size, or a player belongs to more than one group.
    /// </exception>
    public Round(IEnumerable<Group> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);

        var copy = groups.ToImmutableHashSet();

        if (copy.Contains(null!))
            throw new ArgumentNullException(nameof(groups), "Groups cannot contain null.");

        if (copy.IsEmpty)
            throw new ArgumentException("Round cannot be empty.", nameof(groups));

        if (copy.Select(group => group.Players.Count).Distinct().Count() > 1)
            throw new ArgumentException("All groups must have the same number of players.", nameof(groups));

        var players = new HashSet<Player>();

        if (copy.SelectMany(group => group.Players).Any(player => !players.Add(player)))
            throw new ArgumentException("A player cannot belong to multiple groups in the same round.", nameof(groups));

        Groups = copy;
    }

    /// <summary>The groups played in this round.</summary>
    public IReadOnlySet<Group> Groups { get; }

    /// <summary>Checks whether another round has the same groups.</summary>
    public bool Equals(Round? other)
    {
        return other is not null && Groups.SetEquals(other.Groups);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return Equals(obj as Round);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return Groups.Aggregate(0, (hash, group) => hash ^ HashCode.Combine(group));
    }
}