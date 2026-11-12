using AwesomeAssertions;
using SGP.Evaluation.Benchmark;
using Xunit;

namespace SGP.Evaluation.Capacity;

public sealed class RawLogTests : IDisposable
{
    private readonly string dir = Directory.CreateTempSubdirectory("sgp-log-").FullName;

    private string Path => System.IO.Path.Combine(dir, "raw.csv");

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    [Fact]
    public void AppendedRuns_ReadBackOnReopen()
    {
        var first = TestData.Run("a", 2, RunStatus.Satisfied, total: 2);
        var second = TestData.Run("a", 4, RunStatus.Timeout) with { Detail = "said \"no\", twice" };
        var log = new RawLog(Path, 1);

        log.Append(first);
        log.Append(second);

        new RawLog(Path, 1).Records.Should().Equal(first, second);
    }

    [Fact]
    public void LastLineCutShort_Dropped()
    {
        var log = new RawLog(Path, 1);
        log.Append(TestData.Run("a", 2, RunStatus.Satisfied));
        File.AppendAllText(Path, "a,2,2,3,4,,1,SA");

        new RawLog(Path, 1).Records.Should().HaveCount(1);
    }

    [Fact]
    public void BadLineInTheMiddle_Rejected()
    {
        var log = new RawLog(Path, 1);
        log.Append(TestData.Run("a", 2, RunStatus.Satisfied));
        log.Append(TestData.Run("a", 3, RunStatus.Satisfied));
        File.WriteAllLines(Path, File.ReadAllLines(Path).Select((line, i) => i == 1 ? "garbage" : line));

        FluentActions.Invoking(() => new RawLog(Path, 1)).Should().Throw<FormatException>();
    }

    [Fact]
    public void WeeksPastTheLimit_MarkedExpectedUnsat()
    {
        new RawLog(Path, 1).Append(TestData.Run("a", 4, RunStatus.Unsatisfied));

        File.ReadAllLines(Path)[1].Split(',')[5].Should().Be("UNSAT");
    }
}