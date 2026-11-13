using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Common;
using Xunit;

namespace SGP.Solvers.Sat;

public class SatEncoderTests
{
    private static int Schedules(int groups, int size, int weeks)
    {
        var layout = new Layout(new Instance(groups, size, weeks));
        var encoded = SatEncoder.Encode(layout);
        var variables = new List<int>();

        for (var t = 1; t < weeks; t++)
        for (var i = 0; i < layout.Players; i++)
        for (var k = 0; k < groups; k++)
            variables.Add(encoded.Groups[t, i, k]);

        return ModelCounter.Count(encoded.Cnf, variables);
    }

    // The counts are from section 7.1 of the design: rules 1 to 4 leave 8 schedules of 3-3-4 and 3936 of 4-3-4 (rule 5 would halve them).
    [Fact]
    public void ThreeGroupsOfThreeFourWeeks_KeepsEverySchedule()
    {

        Schedules(3, 3, 4).Should().Be(8);
    }

    [Fact]
    public void FourGroupsOfThreeFourWeeks_KeepsEverySchedule()
    {

        Schedules(4, 3, 4).Should().Be(3936);
    }
}
