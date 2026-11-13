using AwesomeAssertions;
using SGP.Domain;
using Xunit;

namespace SGP.Solvers.Common;

public class LayoutTests
{
    [Theory]
    [InlineData(3, 3, 4, 0)] // 9 players meet 8 others, 4 weeks of 2 each
    [InlineData(2, 2, 3, 0)]
    [InlineData(8, 4, 10, 1)] // 31 - 30
    [InlineData(8, 4, 11, -2)] // 31 - 33
    public void Spare_IsOthersMinusMeetingsNeeded(int groups, int size, int weeks, int expected)
    {
        new Layout(new Instance(groups, size, weeks)).Spare.Should().Be(expected);
    }

    [Fact]
    public void FirstWeek_ConsecutivePlayersShareAGroup()
    {
        new Layout(new Instance(3, 3, 4)).FirstWeek().Should().Equal(0, 0, 0, 1, 1, 1, 2, 2, 2);
    }

    [Fact]
    public void MetInFirstWeek_OnlyWithinTheFirstWeekGroup()
    {
        var layout = new Layout(new Instance(3, 3, 4));

        layout.MetInFirstWeek(3, 5).Should().BeTrue();
        layout.MetInFirstWeek(2, 3).Should().BeFalse();
    }

    [Fact]
    public void Anchors_FirstPlayerOfEachOfTheFirstGroups()
    {
        new Layout(new Instance(6, 3, 4)).Anchors.Should().Equal(0, 3, 6);
    }

    [Fact]
    public void PinnedPlayers_SmallerOfGroupsAndSize()
    {
        new Layout(new Instance(6, 3, 4)).PinnedPlayers.Should().Be(3);
        new Layout(new Instance(2, 5, 2)).PinnedPlayers.Should().Be(2);
    }
}
