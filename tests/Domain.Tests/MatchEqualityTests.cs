using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class MatchEqualityTests
{
    [Fact]
    public void SameRoundsSameOrder_Equal()
    {
        var id = Guid.NewGuid();
        var first = new Match([TestData.Round([new Player(id)])]);
        var second = new Match([TestData.Round([new Player(id)])]);

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void DifferentOrder_NotEqual()
    {
        var p = TestData.Players(4);
        var first = TestData.Round([p[0], p[1]], [p[2], p[3]]);
        var second = TestData.Round([p[0], p[2]], [p[1], p[3]]);

        new Match([first, second]).Should().NotBe(new Match([second, first]));
    }

    [Fact]
    public void DifferentRounds_NotEqual()
    {
        new Match([TestData.Round([new Player()])]).Should().NotBe(new Match([TestData.Round([new Player()])]));
    }
}