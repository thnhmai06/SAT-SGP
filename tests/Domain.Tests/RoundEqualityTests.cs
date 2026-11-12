using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class RoundEqualityTests
{
    [Fact]
    public void SameGroups_Equal()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var first = TestData.Round([new Player(a), new Player(b)]);
        var second = TestData.Round([new Player(b), new Player(a)]);

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void DifferentGroups_NotEqual()
    {
        TestData.Round([new Player()]).Should().NotBe(TestData.Round([new Player()]));
    }

    [Fact]
    public void SamePartition_SingleSetEntry()
    {
        var id = Guid.NewGuid();
        var rounds = new HashSet<Round> { TestData.Round([new Player(id)]) };

        rounds.Add(TestData.Round([new Player(id)])).Should().BeFalse();
    }
}