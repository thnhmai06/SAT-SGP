using System.Diagnostics;
using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Contracts;
using Xunit;

namespace SGP.Evaluation.Benchmark;

public class WorkerRunTests
{
    private static readonly Instance Instance = new(2, 2, 3);

    [Fact]
    public void Initialize_NotCountedAsPrep()
    {
        var report =
            Worker.Run(
                new FakeSolver(TimeSpan.FromMilliseconds(400), TimeSpan.Zero,
                    _ => new SolveOutcome(SolveStatus.Unknown)), Instance, TimeSpan.FromSeconds(10), 1);

        report.PrepNanos.Should().BeLessThan(200_000_000);
    }

    [Fact]
    public void Build_CountedAsPrepAndTakenFromTheLimit()
    {
        TimeSpan? given = null;
        var report = Worker.Run(new FakeSolver(TimeSpan.Zero, TimeSpan.FromMilliseconds(400), limit =>
        {
            given = limit;

            return new SolveOutcome(SolveStatus.Unknown);
        }), Instance, TimeSpan.FromSeconds(10), 1);

        report.PrepNanos.Should().BeGreaterThanOrEqualTo(350_000_000);
        given.Should().BeLessThan(TimeSpan.FromSeconds(9.7));
    }

    [Fact]
    public void PrepPastTheLimit_SolverGetsNoTime()
    {
        TimeSpan? given = null;
        Worker.Run(new FakeSolver(TimeSpan.Zero, TimeSpan.FromMilliseconds(200), limit =>
        {
            given = limit;

            return new SolveOutcome(SolveStatus.Unknown);
        }), Instance, TimeSpan.FromMilliseconds(50), 1);

        given.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void NoLimit_PassedOnToTheSolver()
    {
        TimeSpan? given = null;
        Worker.Run(new FakeSolver(TimeSpan.Zero, TimeSpan.FromMilliseconds(100), limit =>
        {
            given = limit;

            return new SolveOutcome(SolveStatus.Unknown);
        }), Instance, Timeout.InfiniteTimeSpan, 1);

        given.Should().Be(Timeout.InfiniteTimeSpan);
    }

    [Fact]
    public void ChildProcess_CountedInSolveTime()
    {
        var report = Worker.Run(new FakeSolver(TimeSpan.Zero, TimeSpan.Zero, _ =>
        {
            // A child that keeps a CPU busy for 300 ms, as Kissat would.
            using var child = Process.Start("/bin/sh",
                ["-c", "end=$(($(date +%s%N) + 300000000)); while [ $(date +%s%N) -lt $end ]; do :; done"]);
            child.WaitForExit();

            return new SolveOutcome(SolveStatus.Unknown);
        }), Instance, TimeSpan.FromSeconds(10), 1);

        report.SolveNanos.Should().BeGreaterThanOrEqualTo(250_000_000);
    }

    [Fact]
    public void FoundMatch_ReportedAsValidSchedule()
    {
        var p = Enumerable.Range(0, 4).Select(_ => new Player()).ToArray();

        Round R(int a, int b, int c, int d)
        {
            return new Round([new Group([p[a], p[b]]), new Group([p[c], p[d]])]);
        }

        var match = new Match([R(0, 1, 2, 3), R(0, 2, 1, 3), R(0, 3, 1, 2)]);

        var report =
            Worker.Run(
                new FakeSolver(TimeSpan.Zero, TimeSpan.Zero, _ => new SolveOutcome(SolveStatus.Satisfied, match)),
                Instance, TimeSpan.FromSeconds(10), 1);

        report.Status.Should().Be(SolveStatus.Satisfied);
        SolutionValidator.Check(Instance, report.Rounds).Should().BeNull();
    }

    [Fact]
    public void UnknownWithMatch_ScheduleStillReported()
    {
        var p = Enumerable.Range(0, 4).Select(_ => new Player()).ToArray();
        var round = new Round([new Group([p[0], p[1]]), new Group([p[2], p[3]])]);
        var match = new Match([round, round]);

        var report = Worker.Run(
            new FakeSolver(TimeSpan.Zero, TimeSpan.Zero, _ => new SolveOutcome(SolveStatus.Unknown, match)),
            Instance, TimeSpan.FromSeconds(10), 1);

        report.Status.Should().Be(SolveStatus.Unknown);
        report.Rounds.Should().HaveCount(2);
    }

    private sealed class FakeSolver(TimeSpan initialize, TimeSpan build, Func<TimeSpan, SolveOutcome> solve) : ISolver
    {
        public string Name => "fake";

        public void Initialize()
        {
            Spin(initialize);
        }

        public ISolverModel Build(Instance instance, int threads)
        {
            Spin(build);

            return new Model(solve);
        }

        // Busy, not asleep: the worker reports CPU time.
        private static void Spin(TimeSpan time)
        {
            var clock = Stopwatch.StartNew();

            while (clock.Elapsed < time)
            {
            }
        }

        private sealed class Model(Func<TimeSpan, SolveOutcome> solve) : ISolverModel
        {
            public SolveOutcome Solve(TimeSpan timeLimit)
            {
                return solve(timeLimit);
            }

            public void Dispose()
            {
            }
        }
    }
}