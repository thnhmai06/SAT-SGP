using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class RoundCreateTests
{
    [Fact]
    public void Groups_Kept()
    {
        var p = TestData.Players(4);
        var groups = new[] { TestData.Group(p[0], p[1]), TestData.Group(p[2], p[3]) };

        new Round(groups).Groups.Should().BeEquivalentTo(groups);
    }

    [Fact]
    public void NullGroups_Rejected()
    {
        FluentActions.Invoking(() => new Round(null!)).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void EmptyGroups_Rejected()
    {
        FluentActions.Invoking(() => new Round([])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void NullGroup_Rejected()
    {
        FluentActions.Invoking(() => new Round([null!])).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void DifferentSizes_Rejected()
    {
        var p = TestData.Players(5);

        FluentActions.Invoking(() => TestData.Round([p[0], p[1]], [p[2], p[3], p[4]])).Should()
            .Throw<ArgumentException>();
    }

    [Fact]
    public void SharedPlayer_Rejected()
    {
        var p = TestData.Players(3);

        FluentActions.Invoking(() => TestData.Round([p[0], p[1]], [p[0], p[2]])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SharedPlayerById_Rejected()
    {
        var id = Guid.NewGuid();

        FluentActions.Invoking(() => TestData.Round([new Player(id), new Player()], [new Player(id), new Player()]))
            .Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SourceChanged_RoundUnchanged()
    {
        var group = TestData.Group(new Player());
        var source = new HashSet<Group> { group };
        var round = new Round(source);

        source.Clear();

        round.Groups.Should().BeEquivalentTo([group]);
    }
}