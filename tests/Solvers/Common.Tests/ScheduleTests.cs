using AwesomeAssertions;
using SGP.Domain;
using Xunit;

namespace SGP.Solvers.Common;

public class ScheduleTests
{
    [Fact]
    public void Rounds_GroupPlayersByTheirGroupNumber()
    {
        var layout = new Layout(new Instance(2, 2, 2));

        Schedule.Rounds(layout, [[0, 0, 1, 1], [0, 1, 0, 1]]).Should()
            .BeEquivalentTo(
                new[] { new[] { new[] { 0, 1 }, new[] { 2, 3 } }, new[] { new[] { 0, 2 }, new[] { 1, 3 } } });
    }

    [Fact]
    public void ToMatch_KeepsTheStructureAndIsValid()
    {
        var match = Schedule.ToMatch([[[0, 1], [2, 3]], [[0, 2], [1, 3]], [[0, 3], [1, 2]]]);

        match.Rounds.Should().HaveCount(3);
        match.Validate().Should().BeTrue();
    }

    [Fact]
    public void ToMatch_RepeatedPairIsHeldButInvalid()
    {
        Schedule.ToMatch([[[0, 1], [2, 3]], [[0, 1], [2, 3]]]).Validate().Should().BeFalse();
    }
}