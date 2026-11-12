using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>Decisions that need the runs of every solver at once.</summary>
public static class Verdicts
{
    /// <summary>
    ///     Marks every Unsatisfied answer as <see cref="RunStatus.InvalidUnsatisfied" /> for an instance that some run
    ///     solved with a valid schedule.
    /// </summary>
    public static IReadOnlyList<RunRecord> Reconcile(IReadOnlyList<RunRecord> records)
    {
        var solved = records.Where(r => r.Status == RunStatus.Satisfied).Select(r => r.Instance).ToHashSet();

        return solved.Count == 0
            ? records
            :
            [
                .. records.Select(r =>
                    r.Status == RunStatus.Unsatisfied && solved.Contains(r.Instance)
                        ? r with
                        {
                            Status = RunStatus.InvalidUnsatisfied, Detail = "another run found a valid schedule"
                        }
                        : r)
            ];
    }
}