namespace SGP.Solvers.Contracts;

/// <summary>What a solver concluded about an instance.</summary>
public enum SolveStatus : byte
{
    /// <summary>A schedule was found.</summary>
    Satisfied,

    /// <summary>No schedule exists.</summary>
    Unsatisfied,

    /// <summary>The solver gave up, for example when its time limit ran out.</summary>
    Unknown
}