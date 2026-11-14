using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Sat;

/// <summary>
///     Solves with Kissat on the NSE encoding of the instance. Kissat runs on one thread, so the thread count is
///     ignored.
/// </summary>
public sealed class SatSolver : ISolver
{
    private string _program = "";

    /// <inheritdoc />
    public string Name => "sat";

    /// <inheritdoc />
    public void Initialize()
    {
        _program = ExternalTool.Find("SGP_KISSAT", "kissat");
    }

    /// <inheritdoc />
    public ISolverModel Build(Instance instance, int threads)
    {
        var layout = new Layout(instance);
        var encoded = SatEncoder.Encode(layout);
        SolverLog.Write($"encoded {encoded.Cnf.Variables} variables and {encoded.Cnf.Clauses} clauses");

        return new Model(_program, layout, encoded);
    }

    private sealed class Model(string program, Layout layout, Encoded encoded) : ISolverModel
    {
        private readonly string _path = Path.GetTempFileName();

        public SolveOutcome Solve(TimeSpan timeLimit)
        {
            if (timeLimit <= TimeSpan.Zero && timeLimit != Timeout.InfiniteTimeSpan)
                return new SolveOutcome(SolveStatus.Unknown);

            var status = encoded.Cnf.Contradictory ? SolveStatus.Unsatisfied : SolveStatus.Unknown;
            var values = Array.Empty<bool>();

            if (!encoded.Cnf.Contradictory)
                (status, values) = Kissat.Run(program, encoded.Cnf, _path, timeLimit);

            return status switch
            {
                SolveStatus.Satisfied => new SolveOutcome(SolveStatus.Satisfied, Decode(values)),
                // Conjectured placements may cut away every schedule, so their lack of one proves nothing.
                SolveStatus.Unsatisfied when layout.Conjectural => new SolveOutcome(SolveStatus.Unknown),
                _ => new SolveOutcome(status)
            };
        }

        public void Dispose()
        {
            File.Delete(_path);
        }

        private Match Decode(bool[] values)
        {
            int[][] weeks =
            [
                .. Enumerable.Range(0, layout.Weeks).Select(l => Enumerable.Range(0, layout.Players)
                    .Select(i => Enumerable.Range(0, layout.Groups)
                        .First(k => values.ElementAtOrDefault(encoded.Groups[l, i, k])))
                    .ToArray())
            ];

            return Schedule.ToMatch(Schedule.Rounds(layout, weeks));
        }
    }
}
