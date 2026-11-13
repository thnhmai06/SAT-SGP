using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Common;
using Xunit;

namespace SGP.Solvers.Sat;

public class SatEncoderTests
{
    private static int Schedules(int groups, int size, int weeks, bool orderWeeks)
    {
        var layout = new Layout(new Instance(groups, size, weeks));
        var encoded = SatEncoder.Encode(layout, orderWeeks);
        var variables = new List<int>();

        for (var t = 1; t < weeks; t++)
        for (var i = 0; i < layout.Players; i++)
        for (var k = 0; k < groups; k++)
            variables.Add(encoded.Groups[t, i, k]);

        return ModelCounter.Count(encoded.Cnf, variables);
    }

    // The counts are from section 7.1 of the design: rules 1 to 4 leave 8 schedules of 3-3-4 and 3936 of 4-3-4, rule 5 halves them or better.
    [Theory]
    [InlineData(3, 3, 4, false, 8)]
    [InlineData(3, 3, 4, true, 4)]
    [InlineData(4, 3, 4, false, 3936)]
    [InlineData(4, 3, 4, true, 1968)]
    public void Encode_CountsSchedulesOfTheDesign(int groups, int size, int weeks, bool orderWeeks, int expected)
    {
        Schedules(groups, size, weeks, orderWeeks).Should().Be(expected);
    }
}