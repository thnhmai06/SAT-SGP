using AwesomeAssertions;
using SGP.Evaluation.Benchmark;
using Xunit;

namespace SGP.Evaluation.Capacity;

/// <summary>
///     With no limit a failed instance has no limit to double, so it costs twice the slowest solved instance: solver
///     a solves in 3 s, so b pays 6 s.
/// </summary>
public sealed class ReportWriterUnlimitedTests : IDisposable
{
    private readonly string dir = Directory.CreateTempSubdirectory("sgp-report-").FullName;

    public ReportWriterUnlimitedTests()
    {
        ReportWriter.Write(dir, CapacityConfig.Default with { TimeoutSeconds = 0, Pairs = [(2, 2)] }, ["a", "b"],
            [TestData.Run("a", 2, RunStatus.Satisfied, total: 3), TestData.Run("b", 2, RunStatus.Error)]);
    }

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    private string Par2(string solver)
    {
        return File.ReadLines(Path.Combine(dir, "metrics.csv")).Skip(1).Select(l => l.Split(',', 3))
            .Single(f => f[0] == "par2_s" && f[1] == solver)[2];
    }

    [Fact]
    public void Par2_SolvedAtItsTime()
    {
        Par2("a").Should().Be("3");
    }

    [Fact]
    public void Par2_FailedAtTwiceTheSlowestSolved()
    {
        Par2("b").Should().Be("6");
    }
}