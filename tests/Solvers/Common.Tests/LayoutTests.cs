using AwesomeAssertions;
using SGP.Domain;
using Xunit;

namespace SGP.Solvers.Common;

public class LayoutTests
{
    private static int?[] Week(Layout layout, int week)
    {
        return [.. Enumerable.Range(0, layout.Players).Select(player => layout.Fixed(week, player))];
    }

    [Fact]
    public void Fixed_FirstWeekIsConsecutivePlayers()
    {
        Week(new Layout(new Instance(3, 2, 3)), 0).Should().Equal(0, 0, 1, 1, 2, 2);
    }

    [Fact]
    public void Fixed_LaterWeeksPinThePlayersBelowTheSmallerOfGroupsAndSize()
    {
        Week(new Layout(new Instance(4, 3, 3)), 2).Should().Equal(0, 1, 2, null, null, null, null, null, null, null,
            null, null);
        Week(new Layout(new Instance(2, 5, 2)), 1).Should().Equal(0, 1, null, null, null, null, null, null, null, null);
    }

    [Fact]
    public void Fixed_SecondWeekOfCompleteInstanceIsPlayerModSize()
    {
        var layout = new Layout(new Instance(3, 3, 4));

        Week(layout, 1).Should().Equal(0, 1, 2, 0, 1, 2, 0, 1, 2);
        Week(layout, 2).Should().Equal(0, 1, 2, null, null, null, null, null, null);
    }

    [Theory]
    [InlineData(3, 3, 4, true)]
    [InlineData(3, 3, 3, false)]
    [InlineData(4, 3, 4, false)]
    public void Complete_OnlyForSizeSizeSizePlusOne(int groups, int size, int weeks, bool expected)
    {
        new Layout(new Instance(groups, size, weeks)).Complete.Should().Be(expected);
    }

    [Fact]
    public void Distinct_PlayersFromSizeOnOfCompleteInstance()
    {
        var layout = new Layout(new Instance(3, 3, 4));

        layout.Distinct(2).Should().BeFalse();
        layout.Distinct(3).Should().BeTrue();
        new Layout(new Instance(3, 3, 3)).Distinct(3).Should().BeFalse();
    }

    [Fact]
    public void FirstWeek_ConsecutivePlayersShareAGroup()
    {
        new Layout(new Instance(3, 3, 4)).FirstWeek().Should().Equal(0, 0, 0, 1, 1, 1, 2, 2, 2);
    }
}
