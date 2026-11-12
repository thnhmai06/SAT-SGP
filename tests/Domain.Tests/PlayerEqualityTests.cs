using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class PlayerEqualityTests
{
    [Fact]
    public void SameId_Equal()
    {
        var id = Guid.NewGuid();
        var first = new Player(id);
        var second = new Player(id);

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void DifferentId_NotEqual()
    {
        new Player().Should().NotBe(new Player());
    }

    [Fact]
    public void SameId_SingleSetEntry()
    {
        var id = Guid.NewGuid();
        var players = new HashSet<Player> { new(id) };

        players.Add(new Player(id)).Should().BeFalse();
        players.Should().ContainSingle();
    }
}