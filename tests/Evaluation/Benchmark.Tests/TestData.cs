namespace SGP.Evaluation.Benchmark;

internal static class TestData
{
    /// <summary>A valid schedule for 2 groups of 2 players over 3 weeks.</summary>
    public static readonly int[][][] Rounds =
    [
        [[0, 1], [2, 3]],
        [[0, 2], [1, 3]],
        [[0, 3], [1, 2]]
    ];
}