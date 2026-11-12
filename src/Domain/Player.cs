namespace SGP.Domain;

/// <summary>A golfer taking part in a social golfer problem instance.</summary>
/// <param name="Id">
///     The unique identifier of the player; two players are the same golfer exactly when their identifiers
///     are equal.
/// </param>
public sealed record Player(Guid Id)
{
    /// <summary>Creates a player with a new unique identifier.</summary>
    public Player() : this(Guid.NewGuid())
    {
    }
}