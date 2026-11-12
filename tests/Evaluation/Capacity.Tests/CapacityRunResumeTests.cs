using AwesomeAssertions;
using SGP.Evaluation.Benchmark;
using Xunit;

namespace SGP.Evaluation.Capacity;

public sealed class CapacityRunResumeTests : IDisposable
{
    private readonly CapacityConfig config = new(5, 2, 1, 1, [(2, 2), (3, 2)]);
    private readonly string dir = Directory.CreateTempSubdirectory("sgp-run-").FullName;

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    // Solves up to two weeks, gives up on three, and proves four unsatisfiable.
    private static RunStatus Answer(RunRequest request)
    {
        return request.Instance.Weeks switch
        {
            <= 2 => RunStatus.Satisfied,
            3 => RunStatus.Timeout,
            _ => RunStatus.Unsatisfied
        };
    }

    private static string[] Key(IEnumerable<RunRecord> records)
    {
        return
        [
            .. records.Select(r =>
                    $"{r.Solver} {r.Instance.Groups}-{r.Instance.GroupSize}-{r.Instance.Weeks} r{r.Repetition} {r.Status}")
                .Order()
        ];
    }

    [Fact]
    public void InterruptedSweep_ContinuesWithoutRepeatsAndEndsTheSame()
    {
        var whole = new TestData.ScriptedRunner(Answer);
        new CapacityRun(config, whole, Path.Combine(dir, "whole")).Run(["a", "b"], null,
            TestContext.Current.CancellationToken);
        var expected = Key(new RawLog(Path.Combine(dir, "whole", "raw.csv"), 1).Records);

        // Keep half of the saved lines and cut the last one short, as a crash during a write would.
        var cut = Path.Combine(dir, "cut");
        Directory.CreateDirectory(cut);
        var lines = File.ReadAllLines(Path.Combine(dir, "whole", "raw.csv"));
        File.WriteAllLines(Path.Combine(cut, "raw.csv"), lines.Take(lines.Length / 2));
        File.AppendAllText(Path.Combine(cut, "raw.csv"), lines[lines.Length / 2][..12]);
        Metadata.Ensure(cut, config);

        var resumed = new TestData.ScriptedRunner(Answer);
        new CapacityRun(config, resumed, cut).Run(["a", "b"], null, TestContext.Current.CancellationToken);

        Key(new RawLog(Path.Combine(cut, "raw.csv"), 1).Records).Should().Equal(expected);
        var asked = resumed.Asked.Select(r =>
            $"{r.Solver} {r.Instance.Groups}-{r.Instance.GroupSize}-{r.Instance.Weeks} r{r.Repetition}");
        asked.Should().OnlyHaveUniqueItems();
        resumed.Asked.Count.Should().BeLessThan(whole.Asked.Count);
    }

    [Fact]
    public void FinishedSweep_AsksNothingAndWritesTheReport()
    {
        new CapacityRun(config, new TestData.ScriptedRunner(Answer), dir).Run(["a"], null,
            TestContext.Current.CancellationToken);
        var again = new TestData.ScriptedRunner(Answer);

        new CapacityRun(config, again, dir).Run(["a"], null, TestContext.Current.CancellationToken);

        again.Asked.Should().BeEmpty();
        new[] { "summary.csv", "metrics.csv", "profile.csv", "scaling.csv", "raw.csv" }.Should()
            .OnlyContain(f => File.Exists(Path.Combine(dir, f)));
    }

    [Fact]
    public void FailingSolver_SweepStopsButProofStillRuns()
    {
        var runner = new TestData.ScriptedRunner(_ => RunStatus.Timeout);
        new CapacityRun(config with { Pairs = [(2, 2)] }, runner, dir).Run(["a"], null,
            TestContext.Current.CancellationToken);

        runner.Asked.Select(r => (r.Instance.Weeks, r.Repetition)).Should().Equal((2, 1), (4, 1));
    }

    [Fact]
    public void Cancelled_SavedRunsKept()
    {
        using var cancel = new CancellationTokenSource();
        var runner = new TestData.ScriptedRunner(request =>
        {
            cancel.Cancel();

            return RunStatus.Satisfied;
        });

        FluentActions.Invoking(() => new CapacityRun(config, runner, dir).Run(["a"], null, cancel.Token)).Should()
            .Throw<OperationCanceledException>();
        new RawLog(Path.Combine(dir, "raw.csv"), 1).Records.Should().HaveCount(1);
    }
}