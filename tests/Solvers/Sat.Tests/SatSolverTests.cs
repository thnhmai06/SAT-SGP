using AwesomeAssertions;
using SGP.Domain;
using SGP.Evaluation.Benchmark;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;
using Xunit;

namespace SGP.Solvers.Sat;

public class SatSolverTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private static bool ToolMissing
    {
        get
        {
            try
            {
                ExternalTool.Find("SGP_KISSAT", "kissat");
                ExternalTool.Find("SGP_DRAT_TRIM", "drat-trim");

                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }
    }

    private static WireReport Solve(int groups, int size, int weeks)
    {
        Assert.SkipWhen(ToolMissing, "kissat or drat-trim is not installed");

        return Worker.Run(new SatSolver(), new Instance(groups, size, weeks), Limit, 1);
    }

    [Theory]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    [InlineData(4, 4, 5)]
    [InlineData(6, 3, 6)]
    [InlineData(6, 4, 5)]
    public void Solve_FeasibleInstance_ValidSchedule(int groups, int size, int weeks)
    {
        var report = Solve(groups, size, weeks);

        report.Status.Should().Be(SolveStatus.Satisfied);
        SolutionValidator.Check(new Instance(groups, size, weeks), report.Rounds).Should().BeNull();
        Schedule.ToMatch(report.Rounds).Validate().Should().BeTrue();
    }

    [Theory]
    [InlineData(2, 3, 2)]
    [InlineData(3, 3, 5)]
    [InlineData(4, 3, 5)]
    public void Solve_InfeasibleInstance_Unsatisfied(int groups, int size, int weeks)
    {
        var report = Solve(groups, size, weeks);

        report.Status.Should().Be(SolveStatus.Unsatisfied);
        report.Rounds.Should().BeEmpty();
    }

    [Fact]
    public void Solve_OneWeek_Satisfied()
    {
        Solve(3, 3, 1).Status.Should().Be(SolveStatus.Satisfied);
    }

    [Fact]
    public void Solve_HardInstanceWithTinyLimit_Unknown()
    {
        Assert.SkipWhen(ToolMissing, "kissat or drat-trim is not installed");
        var solver = new SatSolver();
        solver.Initialize();
        using var model = solver.Build(new Instance(6, 6, 7), 1);

        model.Solve(TimeSpan.FromMilliseconds(1)).Status.Should().Be(SolveStatus.Unknown);
    }

    [Fact]
    public void Solve_NoTimeLeft_UnknownWithoutRunning()
    {
        Assert.SkipWhen(ToolMissing, "kissat or drat-trim is not installed");
        var solver = new SatSolver();
        solver.Initialize();
        using var model = solver.Build(new Instance(2, 2, 3), 1);

        model.Solve(TimeSpan.Zero).Status.Should().Be(SolveStatus.Unknown);
    }
}