using SGP.Domain;

namespace SGP.Solvers.Contracts;

/// <summary>
///     The result of one solve: the conclusion and a schedule. A <see cref="SolveStatus.Satisfied" /> outcome always has
///     one and it is valid. Any other outcome may carry the best schedule found, which can break the rules, for
///     example the one with the fewest repeated meetings.
/// </summary>
public sealed record SolveOutcome
{
    /// <summary>Creates an outcome.</summary>
    /// <exception cref="ArgumentException">
    ///     <paramref name="status" /> is <see cref="SolveStatus.Satisfied" /> without a
    ///     <paramref name="match" />.
    /// </exception>
    public SolveOutcome(SolveStatus status, Match? match = null)
    {
        if (status == SolveStatus.Satisfied && match is null)
            throw new ArgumentException("A satisfied outcome needs a match.", nameof(match));

        Status = status;
        Match = match;
    }

    /// <summary>What the solver concluded.</summary>
    public SolveStatus Status { get; }

    /// <summary>The schedule found, or <see langword="null" /> when none was. It is valid only when the status is Satisfied.</summary>
    public Match? Match { get; }
}