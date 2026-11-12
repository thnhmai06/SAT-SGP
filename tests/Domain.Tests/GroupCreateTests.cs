using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class GroupCreateTests
{
    [Fact]
    public void Players_Kept()
    {
        var players = TestData.Players(2);

        new Group(players).Players.Should().BeEquivalentTo(players);
    }

    [Fact]
    public void NullPlayers_Rejected()
    {
        FluentActions.Invoking(() => new Group(null!)).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void EmptyPlayers_Rejected()
    {
        FluentActions.Invoking(() => new Group([])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void NullPlayer_Rejected()
    {
        FluentActions.Invoking(() => new Group([null!])).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void SourceChanged_GroupUnchanged()
    {
        var first = new Player();
        var source = new HashSet<Player> { first };
        var group = new Group(source);

        source.Remove(first);
        source.Add(new Player());

        group.Players.Should().BeEquivalentTo([first]);
    }
}