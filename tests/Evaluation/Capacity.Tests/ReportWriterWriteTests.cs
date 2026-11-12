using AwesomeAssertions;
using SGP.Evaluation.Benchmark;
using Xunit;

namespace SGP.Evaluation.Capacity;

/// <summary>
///     Solver a solves (2,2) at 2 weeks in 1, 2 and 3 s, at 3 weeks in 4 s, and proves 4 weeks impossible in 6 s.
///     Solver b times out at 2 weeks and runs nothing else. The limit is 300 s, so a missing result counts as 600 s.
/// </summary>
public sealed class ReportWriterWriteTests : IDisposable
{
    private readonly CapacityConfig config = CapacityConfig.Default with { Pairs = [(2, 2)] };
    private readonly string dir = Directory.CreateTempSubdirectory("sgp-report-").FullName;

    public ReportWriterWriteTests()
    {
        ReportWriter.Write(dir, config, ["a", "b"],
        [
            TestData.Run("a", 2, RunStatus.Satisfied), TestData.Run("a", 2, RunStatus.Satisfied, 2, 2),
            TestData.Run("a", 2, RunStatus.Satisfied, 3, 3),
            TestData.Run("a", 3, RunStatus.Satisfied, 1, 4),
            TestData.Run("a", 4, RunStatus.Unsatisfied, 1, 6), TestData.Run("a", 4, RunStatus.Unsatisfied, 2, 6),
            TestData.Run("a", 4, RunStatus.Unsatisfied, 3, 6),
            TestData.Run("b", 2, RunStatus.Timeout)
        ]);
    }

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    private string Metric(string name, string solver)
    {
        return File.ReadLines(Path.Combine(dir, "metrics.csv")).Skip(1).Select(l => l.Split(',', 3))
            .Single(f => f[0] == name && f[1] == solver)[2];
    }

    [Fact]
    public void SolvedCounts_SplitBySatAndUnsat()
    {
        Metric("sat_solved", "a").Should().Be("2");
        Metric("unsat_proven", "a").Should().Be("1");
        Metric("sat_solved", "b").Should().Be("0");
    }

    [Fact]
    public void StatusCounts_CountRuns()
    {
        Metric("timeout_runs", "b").Should().Be("1");
    }

    [Fact]
    public void WMax_LargestWeeksSolvedWithoutAGap()
    {
        Metric("wmax_by_pair", "a").Should().Be("2-2:3");
    }

    [Fact]
    public void UniqueSolved_OnlyWhatNoOtherSolverSolved()
    {
        Metric("unique_solved", "a").Should().Be("3");
        Metric("unique_solved", "b").Should().Be("0");
    }

    [Fact]
    public void Par2_AverageOfMedianTimesWithFailuresAtTwiceTheLimit()
    {
        Metric("par2_s", "a").Should().Be("4");
        Metric("par2_s", "b").Should().Be("600");
    }

    [Fact]
    public void MedianTotal_MiddleOfTheInstanceMedians()
    {
        Metric("median_total_s", "a").Should().Be("4");
    }

    [Fact]
    public void MedianTotalBySatAndUnsat()
    {
        Metric("median_total_sat_s", "a").Should().Be("3");
        Metric("median_total_unsat_s", "a").Should().Be("6");
    }

    [Fact]
    public void PrepAndSolve_QuarterAndThreeQuartersOfTotal()
    {
        Metric("median_prep_s", "a").Should().Be("1");
        Metric("median_solve_s", "a").Should().Be("3");
    }

    [Fact]
    public void Overhead_WallMinusTotal()
    {
        Metric("median_overhead_s", "a").Should().Be("0.5");
    }

    [Fact]
    public void Spread_OnlyFromInstancesWithTwoOrMoreSolvedRuns()
    {
        Metric("median_iqr_s", "a").Should().Be("0.5");
        Metric("median_cv", "a").Should().Be("0.25");
    }

    [Fact]
    public void Profile_FractionOfInstancesWithinFactorOfTheBest()
    {
        Metric("rho_tau2", "a").Should().Be("1");
        Metric("rho_tau2", "b").Should().Be("0");
    }

    [Fact]
    public void Memory_MedianAndMaxOfRuns()
    {
        Metric("median_peak_rss_mb", "a").Should().Be("10");
        Metric("max_peak_rss_mb", "a").Should().Be("10");
    }

    [Fact]
    public void Summary_OneLinePerSolverAndInstanceWithNotRunFilledIn()
    {
        var rows = File.ReadLines(Path.Combine(dir, "summary.csv")).Skip(1).Select(l => l.Split(',')).ToList();

        rows.Should().HaveCount(6);
        rows.Single(r => r[0] == "b" && r[3] == "3")[13].Should().Be("NOT_RUN");
        rows.Single(r => r[0] == "a" && r[3] == "2")[14].Should().Be("y");
        rows.Single(r => r[0] == "a" && r[3] == "4")[5].Should().Be("UNSAT");
    }

    [Fact]
    public void Profile_HasNinetyNineSteps()
    {
        var lines = File.ReadAllLines(Path.Combine(dir, "profile.csv"));

        lines[0].Should().Be("tau,solver,fraction");
        lines.Should().HaveCount(1 + 100 * 2);
    }

    [Fact]
    public void Scaling_ListsEveryInstanceForEverySolver()
    {
        File.ReadAllLines(Path.Combine(dir, "scaling.csv")).Should().HaveCount(1 + 3 * 2);
    }
}