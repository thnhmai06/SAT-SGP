using AwesomeAssertions;
using Xunit;

namespace SGP.Solvers.Ilp;

public class PartitionOfTests
{
    private static Func<int, int, bool> Pairs(params (int, int)[] pairs)
    {
        return (a, b) => pairs.Contains((a, b)) || pairs.Contains((b, a));
    }

    [Fact]
    public void Components_NumberedBySmallestPlayer()
    {
        Partition.Of(4, 2, Pairs((0, 3), (1, 2))).Should().Equal(0, 1, 1, 0);
    }

    [Fact]
    public void ChainOfMates_OneGroup()
    {
        Partition.Of(3, 3, Pairs((0, 1), (1, 2))).Should().Equal(0, 0, 0);
    }

    [Fact]
    public void WrongSize_Null()
    {
        Partition.Of(4, 2, Pairs((0, 1), (1, 2))).Should().BeNull();
    }
}
