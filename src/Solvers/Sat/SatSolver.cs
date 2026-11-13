using System;
using System.IO;
using System.Linq;
using System.Threading;
using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Sat;

/// <summary>Solves with Kissat on a CNF encoding of the instance. Kissat runs on one thread, so the thread count is ignored.</summary>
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

        return new Model(_program, layout, SatEncoder.Encode(layout));
    }

    private sealed class Model(string program, Layout layout, Encoded encoded) : ISolverModel
    {
        private readonly string _path = Path.GetTempFileName();

        public SolveOutcome Solve(TimeSpan timeLimit)
        {
            if (timeLimit <= TimeSpan.Zero && timeLimit != Timeout.InfiniteTimeSpan)
                return new SolveOutcome(SolveStatus.Unknown);

            var result = Kissat.Run(program, encoded.Cnf, _path, timeLimit);

            return result.Status == SolveStatus.Satisfied
                ? new SolveOutcome(SolveStatus.Satisfied, Decode(result.Values))
                : new SolveOutcome(result.Status);
        }

        public void Dispose()
        {
            File.Delete(_path);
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
