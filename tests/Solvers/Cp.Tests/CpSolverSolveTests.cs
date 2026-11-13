using AwesomeAssertions;
using SGP.Domain;
using SGP.Evaluation.Benchmark;
using SGP.Solvers.Contracts;
using Xunit;

namespace SGP.Solvers.Cp;

public class CpSolverSolveTests
{
    private static readonly bool Found = Probe();

    private static bool Probe()
    {
        try
        {
            new CpSolver().Initialize();

            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static WireReport Run(int groups, int size, int weeks, TimeSpan? limit = null)
    {
        Assert.SkipUnless(Found, "cpoptimizer is not installed here.");

        return Worker.Run(new CpSolver(), new Instance(groups, size, weeks), limit ?? TimeSpan.FromSeconds(60), 1);
    }

    [Theory]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    [InlineData(4, 4, 5)]
    [InlineData(6, 3, 6)]
    [InlineData(6, 4, 5)]
    [InlineData(5, 3, 1)]
    public void ScheduleExists_ValidSchedule(int groups, int size, int weeks)
    {
        var report = Run(groups, size, weeks);

        report.Status.Should().Be(SolveStatus.Satisfied);
        SolutionValidator.Check(new Instance(groups, size, weeks), report.Rounds).Should().BeNull();
    }

    [Theory]
    [InlineData(2, 3, 2)]
    [InlineData(3, 3, 5)]
    [InlineData(4, 3, 5)]
    public void NoSchedule_Unsatisfied(int groups, int size, int weeks)
    {
        var report = Run(groups, size, weeks);

        report.Status.Should().Be(SolveStatus.Unsatisfied);
        report.Rounds.Should().BeEmpty();
    }

    [Fact]
    public void HardInstanceTinyLimit_UnknownWithoutError()
    {
        Run(7, 3, 10, TimeSpan.FromMilliseconds(50)).Status.Should().Be(SolveStatus.Unknown);
    }

    [Fact]
    public void NoTimeLeft_UnknownAtOnce()
    {
        Run(2, 2, 3, TimeSpan.Zero).Status.Should().Be(SolveStatus.Unknown);
    }
}
