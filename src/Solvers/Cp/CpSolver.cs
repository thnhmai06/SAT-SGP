using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Cp;

/// <summary>Solves with IBM CP Optimizer, run as the <c>cpoptimizer</c> command line tool.</summary>
public sealed class CpSolver : ISolver
{
    private string _tool = "";

    /// <inheritdoc />
    public string Name => "cp";

    /// <inheritdoc />
    public void Initialize()
    {
        _tool = ExternalTool.Find("SGP_CPOPTIMIZER",
            "/opt/ibm/ILOG/CPLEX_Studio222/cpoptimizer/bin/x86-64_linux/cpoptimizer");
    }

    /// <inheritdoc />
    public ISolverModel Build(Instance instance, int threads)
    {
        var layout = new Layout(instance);
        var file = layout.Weeks < 2 ? null : Path.Combine(Path.GetTempPath(), $"sgp-{Guid.NewGuid():N}.cpo");

        if (file is not null)
            File.WriteAllText(file, CpoWriter.Write(layout));

        return new Model(_tool, layout, threads, file);
    }

    private sealed class Model(string tool, Layout layout, int threads, string? file) : ISolverModel
    {
        public SolveOutcome Solve(TimeSpan timeLimit)
        {
            if (timeLimit <= TimeSpan.Zero)
                return new SolveOutcome(SolveStatus.Unknown);

            // One week is week 0 alone: nothing to search.
            if (file is null)
                return new SolveOutcome(SolveStatus.Satisfied,
                    Schedule.ToMatch(Schedule.Rounds(layout, [layout.FirstWeek()])));

            var unlimited = timeLimit == Timeout.InfiniteTimeSpan;
            var seconds = unlimited ? 0 : (int)Math.Ceiling(timeLimit.TotalSeconds);
            var commands = new List<string> { "-c", $"read {file}", $"set Workers {threads}" };

            if (!unlimited)
                commands.Add($"set TimeLimit {seconds}");

            commands.AddRange("optimize", "display solution", "quit");
            // The tool's own limit does not cover reading the model, so it is killed a little later as a safety net.
            var result = ExternalTool.Run(tool, commands, unlimited ? timeLimit : TimeSpan.FromSeconds(seconds + 2));

            var outcome = result.TimedOut ? new SolveOutcome(SolveStatus.Unknown) : CpoOutput.Read(result.Output, layout);

            // Conjectured placements may cut away every schedule, so their lack of one proves nothing.
            return outcome.Status == SolveStatus.Unsatisfied && layout.Conjectural
                ? new SolveOutcome(SolveStatus.Unknown)
                : outcome;
        }

        public void Dispose()
        {
            if (file is not null)
                File.Delete(file);
        }
    }
}