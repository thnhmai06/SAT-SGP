using AwesomeAssertions;
using Xunit;

namespace SGP.Evaluation.Benchmark;

public class ScheduleTextLinesTests
{
    [Fact]
    public void OneLinePerRound_GroupsSeparatedByBar()
    {
        ScheduleText.Lines(TestData.Rounds).Should()
            .Equal("round 1: 0 1 | 2 3", "round 2: 0 2 | 1 3", "round 3: 0 3 | 1 2");
    }
}