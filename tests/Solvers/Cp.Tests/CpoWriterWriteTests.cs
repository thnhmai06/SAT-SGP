using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Common;
using Xunit;

namespace SGP.Solvers.Cp;

public class CpoWriterWriteTests
{
    [Fact]
    public void ZeroSpare_EveryUnmetPairMeetsExactlyOnce()
    {
        var model = CpoWriter.Write(new Layout(new Instance(2, 2, 3)));

        model.Should().Contain("sum([(X0_1==X2_1),(X0_2==X2_2)]) == 1;");
        model.Should().NotContain("X0_1==X1_1");
    }

    [Fact]
    public void SomeSpare_PairsMeetAtMostOnce()
    {
        CpoWriter.Write(new Layout(new Instance(4, 3, 2))).Should().Contain("<= 1;").And.NotContain("== 1;");
    }

    [Fact]
    public void EveryWeekFillsGroupsAndSeparatesWeekZeroGroups()
    {
        var model = CpoWriter.Write(new Layout(new Instance(3, 3, 3)));

        model.Should().Contain("distribute([3,3,3],[0,1,2],[X0_2,");
        model.Should().Contain("allDiff([X3_1,X4_1,X5_1]);");
    }
}
