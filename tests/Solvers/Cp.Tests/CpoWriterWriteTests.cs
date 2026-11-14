using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Common;
using Xunit;

namespace SGP.Solvers.Cp;

public class CpoWriterWriteTests
{
    [Fact]
    public void EveryPairMeetsAtMostOnceOverAllWeeks()
    {
        CpoWriter.Write(new Layout(new Instance(3, 2, 2))).Should()
            .Contain("sum([(X0_0==X2_0),(X0_1==X2_1)]) <= 1;");
    }

    [Fact]
    public void Tight_EveryPairMeetsExactlyOnce()
    {
        CpoWriter.Write(new Layout(new Instance(2, 2, 3))).Should()
            .Contain("sum([(X0_0==X2_0),(X0_1==X2_1),(X0_2==X2_2)]) == 1;");
    }

    [Fact]
    public void FixedPlacementsAreSingleValueDomains()
    {
        var model = CpoWriter.Write(new Layout(new Instance(3, 2, 3)));

        model.Should().Contain("X3_0 = intVar(1..1);");
        model.Should().Contain("X1_2 = intVar(1..1);");
        model.Should().Contain("X2_2 = intVar(0..2);");
    }

    [Fact]
    public void EveryWeekFillsEveryGroup()
    {
        CpoWriter.Write(new Layout(new Instance(3, 3, 3))).Should().Contain("distribute([3,3,3],[0,1,2],[X0_2,");
    }

    [Fact]
    public void CompleteInstance_LaterPlayersChangeGroupEveryWeek()
    {
        var model = CpoWriter.Write(new Layout(new Instance(3, 3, 4)));

        model.Should().Contain("allDiff([X3_1,X3_2,X3_3]);");
        model.Should().NotContain("allDiff([X2_1");
    }

    [Fact]
    public void WeekZeroGroupsAreApartEveryLaterWeek()
    {
        var model = CpoWriter.Write(new Layout(new Instance(3, 3, 3)));

        model.Should().Contain("allDiff([X3_1,X4_1,X5_1]);").And.Contain("allDiff([X6_2,X7_2,X8_2]);");
        model.Should().NotContain("allDiff([X0_0,");
    }
}
