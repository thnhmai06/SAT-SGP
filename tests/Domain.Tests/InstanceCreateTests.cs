using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class InstanceCreateTests
{
    [Theory]
    [InlineData(2, 2, 3)]
    [InlineData(8, 2, 15)]
    [InlineData(3, 3, 4)]
    [InlineData(8, 5, 9)]
    public void MaxWeeks_EveryPlayerMeetsEachOtherAtMostOnce(int groups, int size, int expected)
    {
        new Instance(groups, size, 1).MaxWeeks.Should().Be(expected);
    }

    [Fact]
    public void Players_GroupsTimesSize()
    {
        new Instance(3, 4, 2).Players.Should().Be(12);
    }

    [Theory]
    [InlineData(0, 2, 1)]
    [InlineData(2, 1, 1)]
    [InlineData(2, 2, 0)]
    public void TooSmall_Rejected(int groups, int size, int weeks)
    {
        FluentActions.Invoking(() => new Instance(groups, size, weeks)).Should().Throw<ArgumentOutOfRangeException>();
    }
}