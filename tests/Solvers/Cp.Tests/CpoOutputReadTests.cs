using AwesomeAssertions;
using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;
using Xunit;

namespace SGP.Solvers.Cp;

public class CpoOutputReadTests
{
    private static readonly Layout Layout = new(new Instance(2, 2, 3));

    [Fact]
    public void Solution_BecomesValidMatch()
    {
        const string output = """
                              Solution found.

                              // Feasible solution:
                              X0_1 = intVar(0);
                              X1_1 = intVar(1);
                              X2_1 = intVar(0);
                              X3_1 = intVar(1);
                              X0_2 = intVar(0);
                              X1_2 = intVar(1);
                              X2_2 = intVar(1);
                              X3_2 = intVar(0);
                              """;

        var outcome = CpoOutput.Read(output, Layout);

        outcome.Status.Should().Be(SolveStatus.Satisfied);
        outcome.Match!.Validate().Should().BeTrue();
    }

    [Fact]
    public void Infeasible_Unsatisfied()
    {
        CpoOutput.Read("Infeasible problem.\n\nNo available solution.", Layout).Status.Should()
            .Be(SolveStatus.Unsatisfied);
    }

    [Fact]
    public void NoSolutionYet_Unknown()
    {
        CpoOutput.Read(" ! Search terminated by limit, no solution found.\nNo available solution.", Layout).Status
            .Should().Be(SolveStatus.Unknown);
    }
}
