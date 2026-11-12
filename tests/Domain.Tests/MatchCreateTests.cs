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
    public void DifferentPlayers_Rejected()
    {
        var p = TestData.Players(5);

        // Same group size and no repeated pair, but the fourth player is replaced by the fifth.
        FluentActions.Invoking(() => new Match([
            TestData.Round([p[0], p[1]], [p[2], p[3]]),
            TestData.Round([p[0], p[2]], [p[1], p[4]])
        ])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void DifferentGroupSizes_Rejected()
    {
        var p = TestData.Players(6);

        FluentActions.Invoking(() => new Match([
            TestData.Round([p[0], p[1]], [p[2], p[3]], [p[4], p[5]]),
            TestData.Round([p[0], p[2], p[4]], [p[1], p[3], p[5]])
        ])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RepeatedPair_Rejected()
    {
        var p = TestData.Players(4);

        FluentActions.Invoking(() => new Match([
            TestData.Round([p[0], p[1]], [p[2], p[3]]),
            TestData.Round([p[1], p[0]], [p[3], p[2]])
        ])).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RepeatedPairById_Rejected()
    {
        var ids = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();

        FluentActions.Invoking(() => new Match([
            TestData.Round(Of(0, 1), Of(2, 3)),
            TestData.Round(Of(1, 0), Of(3, 2))
        ])).Should().Throw<ArgumentException>();
        return;

        Player[] Of(params int[] indexes)
        {
            return [.. indexes.Select(i => new Player(ids[i]))];
        }
    }

    [Fact]
    public void PlayersMeetOnce_Accepted()
    {
        var p = TestData.Players(9);

        FluentActions.Invoking(() => new Match([
            TestData.Round([p[0], p[1], p[2]], [p[3], p[4], p[5]], [p[6], p[7], p[8]]),
            TestData.Round([p[0], p[3], p[6]], [p[1], p[4], p[7]], [p[2], p[5], p[8]])
        ])).Should().NotThrow();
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