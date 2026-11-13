using AwesomeAssertions;
using SGP.Solvers.Ilp;
using Xunit;

namespace SGP.Solvers.Ilp;

public class TransitivityBrokenTests
{
    private static Func<int, int, bool> Pairs(params (int, int)[] pairs)
    {
        return (a, b) => pairs.Contains((a, b)) || pairs.Contains((b, a));
    }

    [Fact]
    public void ClosedGroup_NoChain()
    {
        Transitivity.Broken(4, Pairs((0, 1), (1, 2), (0, 2))).Should().BeEmpty();
    }

    [Fact]
    public void Nobody_NoChain()
    {
        Transitivity.Broken(4, Pairs()).Should().BeEmpty();
    }

    [Fact]
    public void OpenChain_FoundOnce()
    {
        Transitivity.Broken(3, Pairs((0, 1), (1, 2))).Should().Equal(new Chain(0, 1, 2));
    }

    [Fact]
    public void Star_EveryPairOfLeavesIsAChain()
    {
        Transitivity.Broken(4, Pairs((0, 1), (0, 2), (0, 3))).Should()
            .BeEquivalentTo([new Chain(1, 0, 2), new Chain(1, 0, 3), new Chain(2, 0, 3)]);
    }
}
