using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class MatchCreateTests
{
    [Fact]
    public void Rounds_KeptInOrder()
    {
        var p = TestData.Players(4);
        var first = TestData.Round([p[0], p[1]], [p[2], p[3]]);
        var second = TestData.Round([p[0], p[2]], [p[1], p[3]]);

        new Match([first, second]).Rounds.Should().Equal(first, second);
    }

    [Fact]
    public void NullRounds_Rejected()
    {
        FluentActions.Invoking(() => new Match(null!)).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void EmptyRounds_Rejected()
    {
        FluentActions.Invoking(() => new Match([])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void NullRound_Rejected()
    {
        FluentActions.Invoking(() => new Match([null!])).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void DifferentPlayers_Invalid()
    {
        var p = TestData.Players(5);

        // Same group size and no repeated pair, but the fourth player is replaced by the fifth.
        new Match([
            TestData.Round([p[0], p[1]], [p[2], p[3]]),
            TestData.Round([p[0], p[2]], [p[1], p[4]])
        ]).Validate().Should().BeFalse();
    }

    [Fact]
    public void DifferentGroupSizes_Invalid()
    {
        var p = TestData.Players(6);

        new Match([
            TestData.Round([p[0], p[1]], [p[2], p[3]], [p[4], p[5]]),
            TestData.Round([p[0], p[2], p[4]], [p[1], p[3], p[5]])
        ]).Validate().Should().BeFalse();
    }

    [Fact]
    public void RepeatedPair_Invalid()
    {
        var p = TestData.Players(4);

        new Match([
            TestData.Round([p[0], p[1]], [p[2], p[3]]),
            TestData.Round([p[1], p[0]], [p[3], p[2]])
        ]).Validate().Should().BeFalse();
    }

    [Fact]
    public void RepeatedPairById_Invalid()
    {
        var ids = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();

        new Match([
            TestData.Round(Of(0, 1), Of(2, 3)),
            TestData.Round(Of(1, 0), Of(3, 2))
        ]).Validate().Should().BeFalse();
        return;

        Player[] Of(params int[] indexes)
        {
            return [.. indexes.Select(i => new Player(ids[i]))];
        }
    }

    [Fact]
    public void PlayersMeetOnce_Valid()
    {
        var p = TestData.Players(9);

        new Match([
            TestData.Round([p[0], p[1], p[2]], [p[3], p[4], p[5]], [p[6], p[7], p[8]]),
            TestData.Round([p[0], p[3], p[6]], [p[1], p[4], p[7]], [p[2], p[5], p[8]])
        ]).Validate().Should().BeTrue();
    }

    [Fact]
    public void SourceChanged_MatchUnchanged()
    {
        var round = TestData.Round([new Player(), new Player()]);
        var source = new List<Round> { round };
        var match = new Match(source);

        source.Clear();

        match.Rounds.Should().Equal(round);
    }
}