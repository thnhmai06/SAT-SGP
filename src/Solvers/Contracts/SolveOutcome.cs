using SGP.Domain;

namespace SGP.Solvers.Contracts;

/// <summary>The result of one solve: the conclusion and, when it is <see cref="SolveStatus.Satisfied" />, the schedule.</summary>
public sealed record SolveOutcome
{
    /// <summary>Creates an outcome.</summary>
    /// <exception cref="ArgumentException">
    ///     <paramref name="status" /> is <see cref="SolveStatus.Satisfied" /> without a
    ///     <paramref name="match" />, or any other status with one.
    /// </exception>
    public SolveOutcome(SolveStatus status, Match? match = null)
    {
        if (status == SolveStatus.Satisfied != match is not null)
            throw new ArgumentException("A match is given exactly when the status is Satisfied.", nameof(match));

        Status = status;
        Match = match;
    }

    /// <summary>What the solver concluded.</summary>
    public SolveStatus Status { get; }

    /// <summary>The schedule found, or <see langword="null" /> when none was.</summary>
    public Match? Match { get; }
}