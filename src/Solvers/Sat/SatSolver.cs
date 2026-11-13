using System.Diagnostics;
using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Sat;

/// <summary>
///     Solves with Kissat on a CNF encoding of the instance. Kissat runs on one thread, so the thread count is ignored.
///     An unsatisfiable answer counts only after drat-trim has checked Kissat's proof.
/// </summary>
public sealed class SatSolver : ISolver
{
    private string? _breakId;
    private string _drat = "";
    private string _program = "";

    /// <inheritdoc />
    public string Name => "sat";

    /// <inheritdoc />
    public void Initialize()
    {
        _program = ExternalTool.Find("SGP_KISSAT", "kissat");
        _drat = ExternalTool.Find("SGP_DRAT_TRIM", "drat-trim");
        // TEMPORARY, for measuring: SGP_SAT_SYM=breakid replaces the hand-written rules with BreakID.
        _breakId = Environment.GetEnvironmentVariable("SGP_SAT_SYM") == "breakid"
            ? ExternalTool.Find("SGP_BREAKID", "breakid")
            : null;
    }

    /// <inheritdoc />
    public ISolverModel Build(Instance instance, int threads)
    {
        var layout = new Layout(instance);

        return new Model(_program, _drat, layout,
            SatEncoder.Encode(layout,
                Environment.GetEnvironmentVariable("SGP_SAT_RULE5") is { } e ? e == "1" : layout.OrderWeeks,
                _breakId is null), _breakId);
    }

    private sealed class Model(string program, string drat, Layout layout, Encoded encoded, string? breakId)
        : ISolverModel
    {
        private readonly string _path = Path.GetTempFileName();
        private readonly string _proof = Path.GetTempFileName();

        public SolveOutcome Solve(TimeSpan timeLimit)
        {
            if (timeLimit <= TimeSpan.Zero && timeLimit != Timeout.InfiniteTimeSpan)
                return new SolveOutcome(SolveStatus.Unknown);

            // An empty clause was added while building: nothing to search and nothing for a proof to show.
            if (encoded.Cnf.Contradictory)
                return new SolveOutcome(SolveStatus.Unsatisfied);

            var clock = Stopwatch.StartNew();
            var result = Kissat.Run(program, encoded.Cnf, _path, _proof, timeLimit, breakId);

            if (result.Status == SolveStatus.Satisfied)
                return new SolveOutcome(SolveStatus.Satisfied, Decode(result.Values));

            if (result.Status != SolveStatus.Unsatisfied)
                return new SolveOutcome(result.Status);

            // Believe Kissat's UNSAT only once its proof checks within the time left.
            var left = timeLimit == Timeout.InfiniteTimeSpan ? timeLimit : timeLimit - clock.Elapsed;

            var verified = (left > TimeSpan.Zero || left == Timeout.InfiniteTimeSpan) &&
                           Drat.Verify(drat, result.Formula, _proof, left);

            return verified
                ? new SolveOutcome(SolveStatus.Unsatisfied)
                : new SolveOutcome(SolveStatus.Unknown);
        }

        public void Dispose()
        {
            File.Delete(_path);
            File.Delete(_path + ".broken");
            File.Delete(_proof);
        }

        private Match Decode(bool[] values)
        {
            int[][] weeks =
            [
                layout.FirstWeek(),
                .. Enumerable.Range(1, layout.Weeks - 1).Select(t => Enumerable.Range(0, layout.Players)
                    .Select(i => Enumerable.Range(0, layout.Groups).First(k => values[encoded.Groups[t, i, k]]))
                    .ToArray())
            ];

            return Schedule.ToMatch(Schedule.Rounds(layout, weeks));
        }
    }
}