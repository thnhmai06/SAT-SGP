using AwesomeAssertions;
using Xunit;

namespace SGP.Evaluation.Benchmark;

public class TimeLimitTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NotPositive_Unlimited(int seconds)
    {
        TimeLimit.FromSeconds(seconds).IsUnlimited().Should().BeTrue();
    }

    [Fact]
    public void Positive_ThatManySeconds()
    {
        TimeLimit.FromSeconds(7).Should().Be(TimeSpan.FromSeconds(7));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(300)]
    [InlineData(0)]
    public void Seconds_RoundTrip(int seconds)
    {
        TimeLimit.ToSeconds(TimeLimit.FromSeconds(seconds)).Should().Be(seconds);
    }

    [Fact]
    public void PartOfASecond_RoundedUp()
    {
        TimeLimit.ToSeconds(TimeSpan.FromMilliseconds(1200)).Should().Be(2);
    }
}