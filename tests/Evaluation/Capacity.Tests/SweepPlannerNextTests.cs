using AwesomeAssertions;
using SGP.Evaluation.Benchmark;
using Xunit;

namespace SGP.Evaluation.Capacity;

/// <summary>For 2 groups of 2 the most weeks that can fit is 3, so the sweep is weeks 2 and 3 and the proof run is week 4.</summary>
public class SweepPlannerNextTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(300);
    private readonly SweepPlanner planner = new(3);

    private (int Weeks, int Rep)? Next(params RunRecord[] records)
    {
        return planner.Next("a", 2, 2, Timeout, records) is { } r ? (r.Instance.Weeks, r.Repetition) : null;
    }

    private static RunRecord Run(int weeks, RunStatus status, int rep = 1)
    {
        return TestData.Run("a", weeks, status, rep);
    }

    [Fact]
    public void NothingRun_StartsAtTwoWeeks()
    {
        Next().Should().Be((2, 1));
    }

    [Fact]
    public void SolvedFirstRun_RepeatsUpToReps()
    {
        Next(Run(2, RunStatus.Satisfied)).Should().Be((2, 2));
    }

    [Fact]
    public void AllRepsSolved_MovesToNextWeek()
    {
        Next(Run(2, RunStatus.Satisfied), Run(2, RunStatus.Satisfied, 2), Run(2, RunStatus.Satisfied, 3)).Should()
            .Be((3, 1));
    }

    [Fact]
    public void FailedFirstRun_EndsSweepAndGoesToProof()
    {
        Next(Run(2, RunStatus.Timeout)).Should().Be((4, 1));
    }

    [Theory]
    [InlineData(RunStatus.Error)]
    [InlineData(RunStatus.InvalidSolution)]
    public void BrokenFirstRun_EndsSweepAndGoesToProof(RunStatus status)
    {
        Next(Run(2, status)).Should().Be((4, 1));
    }

    [Fact]
    public void LaterRepTimesOut_StillRunsAllReps()
    {
        Next(Run(2, RunStatus.Satisfied), Run(2, RunStatus.Timeout, 2)).Should().Be((2, 3));
    }

    [Fact]
    public void MostRepsFailed_EndsSweep()
    {
        Next(Run(2, RunStatus.Satisfied), Run(2, RunStatus.Timeout, 2), Run(2, RunStatus.Timeout, 3)).Should()
            .Be((4, 1));
    }

    [Fact]
    public void UnsatWithinLimit_EndsSweep()
    {
        Next(Run(2, RunStatus.Satisfied), Run(2, RunStatus.Satisfied, 2), Run(2, RunStatus.Satisfied, 3),
                Run(3, RunStatus.Unsatisfied), Run(3, RunStatus.Unsatisfied, 2), Run(3, RunStatus.Unsatisfied, 3))
            .Should()
            .Be((4, 1));
    }

    [Fact]
    public void SweepFinished_ProofIsRunEvenAfterFailure()
    {
        Next(Run(2, RunStatus.Timeout), Run(4, RunStatus.Timeout)).Should().BeNull();
    }

    [Fact]
    public void ProofSolved_RepeatedUpToReps()
    {
        Next(Run(2, RunStatus.Timeout), Run(4, RunStatus.Unsatisfied)).Should().Be((4, 2));
    }

    [Fact]
    public void ProofFinished_NothingLeft()
    {
        Next(Run(2, RunStatus.Timeout), Run(4, RunStatus.Unsatisfied), Run(4, RunStatus.Unsatisfied, 2),
            Run(4, RunStatus.Unsatisfied, 3)).Should().BeNull();
    }

    [Fact]
    public void OtherSolversRuns_DoNotChangeThePlan()
    {
        planner.Next("a", 2, 2, Timeout, [TestData.Run("b", 2, RunStatus.Timeout)])!.Instance.Weeks.Should().Be(2);
    }
}