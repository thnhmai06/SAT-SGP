namespace SGP.Evaluation.Benchmark;

/// <summary>Formats a schedule for people to read.</summary>
public static class ScheduleText
{
    /// <summary>Writes one line per round, the groups separated by <c>|</c>.</summary>
    public static IEnumerable<string> Lines(IReadOnlyList<int[][]> rounds)
    {
        return rounds.Select((round, i) =>
            $"round {i + 1}: {string.Join(" | ", round.Select(group => string.Join(' ', group)))}");
    }
}