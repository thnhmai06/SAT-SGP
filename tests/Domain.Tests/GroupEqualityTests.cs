using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class GroupEqualityTests
{
    [Fact]
    public void SamePlayersAnyOrder_Equal()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var first = TestData.Group(new Player(a), new Player(b));
        var second = TestData.Group(new Player(b), new Player(a));

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void DifferentPlayers_NotEqual()
    {
        TestData.Group(new Player()).Should().NotBe(TestData.Group(new Player()));
    }

    [Fact]
    public void SamePlayers_SingleSetEntry()
    {
        var id = Guid.NewGuid();
        var groups = new HashSet<Group> { TestData.Group(new Player(id)) };

        groups.Add(TestData.Group(new Player(id))).Should().BeFalse();
    }
}