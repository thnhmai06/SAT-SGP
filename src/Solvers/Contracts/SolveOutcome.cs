using System;
using SGP.Domain;

namespace SGP.Solvers.Contracts;

/// <summary>
///     The result of one solve: the conclusion and a schedule. A <see cref="SolveStatus.Satisfied" /> outcome always has
///     one, an <see cref="SolveStatus.Unknown" /> outcome may carry the best schedule found so far, which can break the
///     rules, and an <see cref="SolveStatus.Unsatisfied" /> outcome has none.
/// </summary>
public sealed record SolveOutcome
{
    /// <summary>Creates an outcome.</summary>
    /// <exception cref="ArgumentException">
    ///     <paramref name="status" /> is <see cref="SolveStatus.Satisfied" /> without a
    ///     <paramref name="match" />, or <see cref="SolveStatus.Unsatisfied" /> with one.
    /// </exception>
    public SolveOutcome(SolveStatus status, Match? match = null)
    {
        if (status == SolveStatus.Satisfied != match is not null && status != SolveStatus.Unknown)
            throw new ArgumentException("A match is given exactly when the status is Satisfied, or Unknown at best.",
                nameof(match));

        Status = status;
        Match = match;
    }

    /// <summary>What the solver concluded.</summary>
    public SolveStatus Status { get; }

    /// <summary>The schedule found, or <see langword="null" /> when none was. It is valid only when the status is Satisfied.</summary>
    public Match? Match { get; }
}