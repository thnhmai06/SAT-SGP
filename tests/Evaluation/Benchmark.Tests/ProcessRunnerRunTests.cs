using AwesomeAssertions;
using SGP.Domain;
using Xunit;

namespace SGP.Evaluation.Benchmark;

/// <summary>Runs a shell script as the solver: its first argument after <c>worker</c> picks what it does.</summary>
public sealed class ProcessRunnerRunTests : IDisposable
{
    private const string Script = """
                                  mode=$2; w=$5
                                  header() { sleep 0.3; echo "STATUS $1"; echo "PREP_NANOS 1000"; echo "SOLVE_NANOS 2000"; }
                                  rounds() { i=0; for r in "0 1|2 3" "0 2|1 3" "0 3|1 2"; do i=$((i+1)); [ $i -le $w ] && echo "ROUND $r"; done; }
                                  case $mode in
                                    sat) header SAT; rounds;;
                                    wrongdim) header SAT; echo "ROUND 0 1|2 3";;
                                    unsat) header UNSAT;;
                                    unknown) header UNKNOWN;;
                                    unknownwith) header UNKNOWN; echo "ROUND 0 1|2 3"; echo "ROUND 0 1|2 3";;
                                    unsatwith) header UNSAT; echo "ROUND 0 1|2 3"; echo "ROUND 0 1|2 3";;
                                    garbage) echo hello;;
                                    fail) echo boom >&2; exit 3;;
                                    slowsat) sleep 2.5; header SAT; rounds;;
                                    sleep) sleep 60;;
                                    grandchild) sleep 60 & echo $! > "$(dirname "$0")/grandchild.pid"; wait;;
                                  esac
                                  """;

    private readonly string dir = Directory.CreateTempSubdirectory("sgp-runner-").FullName;
    private readonly ProcessRunner runner;

    public ProcessRunnerRunTests()
    {
        File.WriteAllText(Path.Combine(dir, "fake.sh"), Script);
        runner = new ProcessRunner("/bin/sh", [Path.Combine(dir, "fake.sh")], Path.Combine(dir, "runs"), 1,
            TimeSpan.FromSeconds(1));
    }

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    private RunRecord Run(string mode, int weeks = 3, int timeoutSeconds = 5)
    {
        return runner.Run(new RunRequest(mode, new Instance(2, 2, weeks), 1, TimeSpan.FromSeconds(timeoutSeconds)));
    }

    [Fact]
    public void ValidSchedule_Sat()
    {
        var record = Run("sat");

        record.Status.Should().Be(RunStatus.Satisfied);
        record.PrepSeconds.Should().BeApproximately(1e-6, 1e-9);
        record.SolveSeconds.Should().BeApproximately(2e-6, 1e-9);
        record.WallSeconds.Should().BeGreaterThan(record.TotalSeconds!.Value);
        record.PeakRssTreeMb.Should().BeGreaterThan(0);
        record.Rounds.Should().BeEquivalentTo(TestData.Rounds);
    }

    [Fact]
    public void WrongRoundCount_InvalidSolution()
    {
        Run("wrongdim").Status.Should().Be(RunStatus.InvalidSolution);
    }

    [Fact]
    public void ScheduleForTooManyWeeks_InvalidSolution()
    {
        Run("sat", 4).Status.Should().Be(RunStatus.InvalidSolution);
    }

    [Fact]
    public void ReportedUnsat_Unsat()
    {
        Run("unsat", 4).Status.Should().Be(RunStatus.Unsatisfied);
    }

    [Fact]
    public void ReportedUnknown_Timeout()
    {
        Run("unknown").Status.Should().Be(RunStatus.Timeout);
    }

    [Fact]
    public void ReportedUnknownWithSchedule_TimeoutNamingTheRepeats()
    {
        var record = Run("unknownwith", 2);

        record.Status.Should().Be(RunStatus.Timeout);
        record.Detail.Should().Contain("repeats 2 meetings");
        record.Rounds.Should().HaveCount(2);
    }

    [Fact]
    public void ReportedUnsatWithSchedule_UnsatKeepingTheBestSchedule()
    {
        var record = Run("unsatwith", 2);

        record.Status.Should().Be(RunStatus.Unsatisfied);
        record.Detail.Should().Contain("repeats 2 meetings");
        record.Rounds.Should().HaveCount(2);
    }

    [Fact]
    public void UnreadableOutput_Error()
    {
        Run("garbage").Status.Should().Be(RunStatus.Error);
    }

    [Fact]
    public void NonZeroExit_ErrorWithStderr()
    {
        var record = Run("fail");

        record.Status.Should().Be(RunStatus.Error);
        record.ExitCode.Should().Be(3);
        record.Detail.Should().Be("boom");
    }

    [Fact]
    public void RunPastTheLimit_KilledAsTimeout()
    {
        var record = Run("sleep", timeoutSeconds: 1);

        record.Status.Should().Be(RunStatus.Timeout);
        record.WallSeconds.Should().BeLessThan(10);
    }

    [Fact]
    public void SlowRunPastTheHardLimit_KilledAsTimeout()
    {
        runner.Run(new RunRequest("slowsat", new Instance(2, 2, 3), 1, TimeSpan.FromSeconds(1)),
                TestContext.Current.CancellationToken)
            .Status.Should().Be(RunStatus.Timeout);
    }

    [Fact]
    public void NoLimit_SlowRunNeverKilled()
    {
        runner.Run(new RunRequest("slowsat", new Instance(2, 2, 3), 1, Timeout.InfiniteTimeSpan),
                TestContext.Current.CancellationToken)
            .Status.Should().Be(RunStatus.Satisfied);
    }

    [Fact]
    public void KilledRun_LeavesNoGrandchild()
    {
        Run("grandchild", timeoutSeconds: 1).Status.Should().Be(RunStatus.Timeout);

        var pid = int.Parse(File.ReadAllText(Path.Combine(dir, "grandchild.pid")).Trim());
        Directory.Exists($"/proc/{pid}").Should().BeFalse("the grandchild must die with its parent");
    }

    [Fact]
    public void Cancelled_NothingReported()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        FluentActions
            .Invoking(() => runner.Run(new RunRequest("sleep", new Instance(2, 2, 3), 1, TimeSpan.FromSeconds(30)),
                cancel.Token)).Should().Throw<OperationCanceledException>();
    }
}