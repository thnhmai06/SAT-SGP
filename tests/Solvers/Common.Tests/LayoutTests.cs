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
    public void Different_CompleteInstanceKeepsLaterPlayersApartAcrossWeeks()
    {
        var layout = new Layout(new Instance(3, 3, 4));

        layout.Different.Should().ContainEquivalentOf(new[] { new Cell(1, 3), new Cell(2, 3), new Cell(3, 3) });
        layout.Conjectural.Should().BeFalse();
        new Layout(new Instance(3, 3, 3)).Different.Should().NotContainEquivalentOf(new[] { new Cell(1, 3), new Cell(2, 3) });
    }

    [Fact]
    public void Different_FixedWeekGroupsStayApartAfterwards()
    {
        var layout = new Layout(new Instance(3, 3, 4));

        // Week 0 groups from week 1 on, and on p-p-(p+1) the week 1 groups (j mod p) from week 2 on.
        layout.Different.Should().ContainEquivalentOf(new[] { new Cell(1, 3), new Cell(1, 4), new Cell(1, 5) });
        layout.Different.Should().ContainEquivalentOf(new[] { new Cell(2, 0), new Cell(2, 3), new Cell(2, 6) });
        layout.Different.Should().NotContainEquivalentOf(new[] { new Cell(1, 0), new Cell(1, 3), new Cell(1, 6) });
        new Layout(new Instance(4, 3, 3)).Different.Should().HaveCount(4 * 2);
    }

    [Theory]
    [InlineData(3, 3, 4, true)]
    [InlineData(5, 3, 7, true)]
    [InlineData(4, 3, 5, false)]
    public void Tight_WhenEveryPairMustMeet(int groups, int size, int weeks, bool expected)
    {
        new Layout(new Instance(groups, size, weeks)).Tight.Should().Be(expected);
    }

    [Fact]
    public void EightEightNine_DiagonalOfSecondBlockIsGroupZero()
    {
        var layout = new Layout(new Instance(8, 8, 9));

        layout.Conjectural.Should().BeTrue();
        Enumerable.Range(0, 8).Select(r => layout.Fixed(1 + r, 8 + r)).Should().AllBeEquivalentTo(0);
    }

    [Fact]
    public void NineNineTen_SecondBlockIsSymmetricWithFixedWeekTwo()
    {
        var layout = new Layout(new Instance(9, 9, 10));

        layout.Conjectural.Should().BeTrue();
        layout.Same.Should().Contain((new Cell(1, 10), new Cell(2, 9)));
        Enumerable.Range(9, 9).Select(j => layout.Fixed(2, j)).Should().Equal(1, 8, 0, 2, 3, 4, 5, 6, 7);
    }

    [Fact]
    public void Prime_FixesTheSquareAndAddsTables()
    {
        var layout = new Layout(new Instance(11, 11, 12));

        layout.Conjectural.Should().BeTrue();
        layout.Fixed(2, 11).Should().Be(1);
        layout.Tables.Should().HaveCount(10 * 9);
        layout.Tables[0].Rows.Should().HaveCount(10);
    }

    [Theory]
    [InlineData(5, 5, 6)]
    [InlineData(7, 7, 8)]
    [InlineData(10, 10, 11)]
    public void OtherCompleteInstances_OnlySoundConstraints(int groups, int size, int weeks)
    {
        new Layout(new Instance(groups, size, weeks)).Conjectural.Should().BeFalse();
    }

    [Fact]
    public void FirstWeek_ConsecutivePlayersShareAGroup()
    {
        new Layout(new Instance(3, 3, 4)).FirstWeek().Should().Equal(0, 0, 0, 1, 1, 1, 2, 2, 2);
    }
}
