using AwesomeAssertions;
using SGP.Domain;
using SGP.Evaluation.Benchmark;
using SGP.Solvers.Contracts;
using Xunit;

namespace SGP.Solvers.Ilp;

public class IlpSolverSolveTests
{
    private static readonly Lazy<bool> Loads = new(() =>
    {
        try
        {
            new IlpSolver().Initialize();

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    });

    private static SolveOutcome Solve(Instance instance, TimeSpan limit)
    {
        Assert.SkipUnless(Loads.Value, "Gurobi cannot be loaded here.");

        var solver = new IlpSolver();
        using var model = solver.Build(instance, 1);

        return model.Solve(limit);
    }

    [Theory]
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    [InlineData(4, 4, 5)]
    public void Perfect_Satisfied(int groups, int size, int weeks)
    {
        var instance = new Instance(groups, size, weeks);
        var report = Worker.Run(new IlpSolver(), instance, TimeSpan.FromSeconds(60), 1);

        report.Status.Should().Be(SolveStatus.Satisfied);
        SolutionValidator.Check(instance, report.Rounds).Should().BeNull();
    }

    [Fact]
    public void Satisfied_MatchIsValid()
    {
        var outcome = Solve(new Instance(3, 3, 4), TimeSpan.FromSeconds(60));

        outcome.Status.Should().Be(SolveStatus.Satisfied);
        outcome.Match!.Validate().Should().BeTrue();
    }

    [Theory]
    [InlineData(2, 3, 2)]
    [InlineData(3, 3, 5)]
    [InlineData(4, 3, 5)]
    public void NoSchedule_Unsatisfied(int groups, int size, int weeks)
    {
        var outcome = Solve(new Instance(groups, size, weeks), TimeSpan.FromSeconds(60));

        outcome.Status.Should().Be(SolveStatus.Unsatisfied);
        outcome.Match.Should().BeNull();
    }

    [Fact]
    public void RepeatsNeeded_PenaltyAboveZeroIsUnsatisfied()
    {
        // 3-3-5 is past the counting bound, so every plan repeats a meeting.
        Solve(new Instance(3, 3, 5), TimeSpan.FromSeconds(60)).Status.Should().Be(SolveStatus.Unsatisfied);
    }

    [Fact]
    public void OutOfTime_NeverSatisfiedWithABrokenMatch()
    {
        var outcome = Solve(new Instance(6, 4, 5), TimeSpan.FromMilliseconds(100));

        if (outcome.Status != SolveStatus.Satisfied)
            outcome.Status.Should().Be(SolveStatus.Unknown);
        else
            outcome.Match!.Validate().Should().BeTrue();
    }
}
