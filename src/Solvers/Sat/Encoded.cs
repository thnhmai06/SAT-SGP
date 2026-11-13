namespace SGP.Solvers.Sat;

/// <summary>An instance as a formula.</summary>
/// <param name="Cnf">The formula.</param>
/// <param name="Groups">The variable <c>[week, player, group]</c> that says the player is in the group. Week 0 has none.</param>
internal sealed record Encoded(Cnf Cnf, int[,,] Groups);
