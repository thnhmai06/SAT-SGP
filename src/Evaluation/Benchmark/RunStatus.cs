namespace SGP.Evaluation.Benchmark;

/// <summary>The final verdict of one run, decided by the harness and not taken on trust from the solver.</summary>
public enum RunStatus : byte
{
    /// <summary>A valid schedule was found in time.</summary>
    Satisfied,

    /// <summary>The solver proved in time that no schedule exists.</summary>
    Unsatisfied,

    /// <summary>The solver gave up, ran past the limit, or had to be killed.</summary>
    Timeout,

    /// <summary>The process failed or printed output that could not be read.</summary>
    Error,

    /// <summary>The solver answered Satisfied with a schedule that breaks the rules.</summary>
    InvalidSolution,

    /// <summary>The solver answered Unsatisfied for an instance that another run solved.</summary>
    InvalidUnsatisfied
}

/// <summary>Converts <see cref="RunStatus" /> to and from the names used in the CSV files.</summary>
public static class RunStatusNames
{
    /// <summary>Gets the CSV name of a status.</summary>
    public static string Name(this RunStatus status)
    {
        return status switch
        {
            RunStatus.Satisfied => "SAT",
            RunStatus.Unsatisfied => "UNSAT",
            RunStatus.Timeout => "TIMEOUT",
            RunStatus.Error => "ERROR",
            RunStatus.InvalidSolution => "INVALID_SOLUTION",
            RunStatus.InvalidUnsatisfied => "INVALID_UNSAT",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }

    /// <summary>Reads a CSV name back into a status.</summary>
    /// <exception cref="FormatException"><paramref name="name" /> is not a status name.</exception>
    public static RunStatus Parse(string name)
    {
        return Enum.GetValues<RunStatus>().Select(status => (RunStatus?)status)
                   .FirstOrDefault(status => status!.Value.Name() == name) ??
               throw new FormatException($"Unknown status '{name}'.");
    }

    /// <summary>Checks whether the run reached a trustworthy answer, Satisfied or Unsatisfied.</summary>
    public static bool IsSolved(this RunStatus status)
    {
        return status is RunStatus.Satisfied or RunStatus.Unsatisfied;
    }
}