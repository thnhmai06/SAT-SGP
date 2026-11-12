using AwesomeAssertions;
using SGP.Evaluation.Benchmark;
using Xunit;

namespace SGP.Evaluation.Capacity;

public class VerdictsReconcileTests
{
    [Fact]
    public void UnsatWhereAnotherSolverFoundASchedule_Invalid()
    {
        var result = Verdicts.Reconcile([
            TestData.Run("a", 3, RunStatus.Satisfied), TestData.Run("b", 3, RunStatus.Unsatisfied)
        ]);

        result.Select(r => r.Status).Should().Equal(RunStatus.Satisfied, RunStatus.InvalidUnsatisfied);
    }

    [Fact]
    public void UnsatElsewhere_Kept()
    {
        var result = Verdicts.Reconcile([
            TestData.Run("a", 3, RunStatus.Satisfied), TestData.Run("b", 4, RunStatus.Unsatisfied)
        ]);

        result[1].Status.Should().Be(RunStatus.Unsatisfied);
    }
}