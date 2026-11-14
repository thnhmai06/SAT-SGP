using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Common;
using Xunit;

namespace SGP.Solvers.Sat;

public class SatEncoderTests
{
    // The variable counts of Table 10 of Kieu, Nguyen and To.
    [Theory]
    [InlineData(3, 2, 2, 63)]
    [InlineData(4, 3, 3, 384)]
    [InlineData(5, 5, 6, 3500)]
    [InlineData(9, 9, 10, 62694)]
    public void Encode_HasThePaperVariableCount(int groups, int size, int weeks, int expected)
    {
        SatEncoder.Encode(new Layout(new Instance(groups, size, weeks))).Cnf.Variables.Should().Be(expected);
    }

    [Theory]
    [InlineData(2, 2, 3, true)]
    [InlineData(3, 3, 4, true)]
    [InlineData(2, 3, 2, false)]
    [InlineData(3, 3, 5, false)]
    public void Encode_HasASchedulePreciselyWhenOneExists(int groups, int size, int weeks, bool exists)
    {
        var layout = new Layout(new Instance(groups, size, weeks));
        var encoded = SatEncoder.Encode(layout);
        var variables = new List<int>();

        for (var l = 0; l < weeks; l++)
        for (var i = 0; i < layout.Players; i++)
        for (var k = 0; k < groups; k++)
            variables.Add(encoded.Groups[l, i, k]);

        (ModelCounter.Count(encoded.Cnf, variables) > 0).Should().Be(exists);
    }
}
