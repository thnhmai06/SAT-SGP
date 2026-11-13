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

    private static SolveOutcome Solve(Instance instance, int eagerLimit, bool? orderWeeks)
    {
        Assert.SkipUnless(Loads.Value, "Gurobi cannot be loaded here.");

        using var model = new PairModel(instance, 1, eagerLimit, orderWeeks);

        return model.Solve(TimeSpan.FromSeconds(60));
    }

    // The number of meetings beyond the first, summed over all pairs.
    private static int Repeats(Match match)
    {
        return match.Rounds
            .SelectMany(round => round.Groups)
            .SelectMany(group =>
            {
                var ids = group.Players.Select(player => player.Id).Order().ToArray();

                return from i in Enumerable.Range(0, ids.Length)
                    from j in Enumerable.Range(i + 1, ids.Length - i - 1)
                    select (ids[i], ids[j]);
            })
            .GroupBy(pair => pair)
            .Sum(pair => pair.Count() - 1);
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
        // Unordered weeks: with them 4-3-5 takes longer than the limit to prove.
        var outcome = Solve(new Instance(groups, size, weeks), PairModel.DefaultEagerLimit, false);

        outcome.Status.Should().Be(SolveStatus.Unsatisfied);

        // Past the counting bound the best schedule is kept, but it is never a valid one.
        if (outcome.Match is not null)
            outcome.Match.Validate().Should().BeFalse();
    }

    [Fact]
    public void RepeatsNeeded_UnsatisfiedWithTheBestScheduleThatBreaksTheRules()
    {
        // 3-3-5 is past the counting bound, so every plan repeats a meeting.
        var outcome = Solve(new Instance(3, 3, 5), TimeSpan.FromSeconds(60));

        outcome.Status.Should().Be(SolveStatus.Unsatisfied);
        outcome.Match!.Validate().Should().BeFalse();
        Repeats(outcome.Match).Should().Be(9);
    }

    [Theory]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    [InlineData(4, 4, 5)]
    public void LazyTransitivity_SameAnswerAsEager(int groups, int size, int weeks)
    {
        var instance = new Instance(groups, size, weeks);
        var eager = Solve(instance, PairModel.DefaultEagerLimit, null);
        var lazy = Solve(instance, 0, null);

        lazy.Status.Should().Be(eager.Status);
        lazy.Match!.Validate().Should().BeTrue();
    }

    [Fact]
    public void LazyTransitivity_SameBestScheduleWhenRepeatsAreNeeded()
    {
        var instance = new Instance(3, 3, 5);
        var lazy = Solve(instance, 0, null);

        lazy.Status.Should().Be(SolveStatus.Unsatisfied);
        Repeats(lazy.Match!).Should().Be(Repeats(Solve(instance, PairModel.DefaultEagerLimit, null).Match!));
    }

    [Theory]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    [InlineData(4, 3, 4)]
    [InlineData(4, 4, 5)]
    public void OrderedWeeks_KeepASchedule(int groups, int size, int weeks)
    {
        var outcome = Solve(new Instance(groups, size, weeks), PairModel.DefaultEagerLimit, true);

        outcome.Status.Should().Be(SolveStatus.Satisfied);
        outcome.Match!.Validate().Should().BeTrue();
    }

    [Fact]
    public void OrderedWeeks_KeepTheFewestRepeats()
    {
        var instance = new Instance(3, 3, 5);
        var ordered = Solve(instance, PairModel.DefaultEagerLimit, true);
        var free = Solve(instance, PairModel.DefaultEagerLimit, false);

        Repeats(ordered.Match!).Should().Be(Repeats(free.Match!));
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