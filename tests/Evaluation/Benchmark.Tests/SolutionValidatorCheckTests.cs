using AwesomeAssertions;
using SGP.Domain;
using Xunit;

namespace SGP.Evaluation.Benchmark;

public class SolutionValidatorCheckTests
{
    private static readonly Instance Instance = new(2, 2, 3);

    [Fact]
    public void ValidSchedule_Accepted()
    {
        SolutionValidator.Check(Instance, TestData.Rounds).Should().BeNull();
    }

    [Fact]
    public void WrongRoundCount_Rejected()
    {
        SolutionValidator.Check(Instance, TestData.Rounds[..2]).Should().NotBeNull();
    }

    [Fact]
    public void WrongGroupCount_Rejected()
    {
        SolutionValidator.Check(Instance, [[[0, 1]], .. TestData.Rounds[1..]]).Should().NotBeNull();
    }

    [Fact]
    public void WrongGroupSize_Rejected()
    {
        SolutionValidator.Check(Instance, [[[0, 1, 2], [3]], .. TestData.Rounds[1..]]).Should().NotBeNull();
    }

    [Fact]
    public void PlayerOutOfRange_Rejected()
    {
        SolutionValidator.Check(Instance, [[[0, 1], [2, 4]], .. TestData.Rounds[1..]]).Should().NotBeNull();
    }

    [Fact]
    public void PlayerTwiceInRound_Rejected()
    {
        SolutionValidator.Check(Instance, [[[0, 1], [1, 3]], .. TestData.Rounds[1..]]).Should().NotBeNull();
    }

    [Fact]
    public void PairMeetingTwice_Rejected()
    {
        SolutionValidator.Check(Instance, [TestData.Rounds[0], TestData.Rounds[1], TestData.Rounds[0]]).Should()
            .NotBeNull();
    }
}