using AwesomeAssertions;
using Xunit;

namespace SGP.Solvers.Sat;

public class CardinalityTests
{
    private static int Choose(int n, int k)
    {
        return k < 0 || k > n ? 0 : Enumerable.Range(1, k).Aggregate(1, (acc, i) => acc * (n - k + i) / i);
    }

    private static (Cnf Cnf, int[] Inputs) Inputs(int n)
    {
        var cnf = new Cnf();

        return (cnf, [.. Enumerable.Range(0, n).Select(_ => cnf.NewVariable())]);
    }

    [Theory]
    [InlineData(4, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 1)]
    [InlineData(8, 1)]
    [InlineData(6, 2)]
    [InlineData(8, 3)]
    [InlineData(5, 0)]
    [InlineData(3, 3)]
    public void AtMost_AllowsExactlyTheSubsetsOfThatSize(int n, int k)
    {
        var (cnf, inputs) = Inputs(n);

        Cardinality.AtMost(cnf, inputs, k);

        ModelCounter.Count(cnf, inputs).Should().Be(Enumerable.Range(0, k + 1).Sum(i => Choose(n, i)));
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(6, 3)]
    [InlineData(7, 6)]
    [InlineData(4, 0)]
    public void AtLeast_AllowsExactlyTheSubsetsOfThatSize(int n, int k)
    {
        var (cnf, inputs) = Inputs(n);

        Cardinality.AtLeast(cnf, inputs, k);

        ModelCounter.Count(cnf, inputs).Should().Be(Enumerable.Range(k, n - k + 1).Sum(i => Choose(n, i)));
    }

    [Theory]
    [InlineData(5, 2)]
    [InlineData(8, 1)]
    [InlineData(8, 4)]
    [InlineData(6, 0)]
    public void Exactly_AllowsOnlySubsetsOfThatSize(int n, int k)
    {
        var (cnf, inputs) = Inputs(n);

        Cardinality.Exactly(cnf, inputs, k);

        ModelCounter.Count(cnf, inputs).Should().Be(Choose(n, k));
    }

    [Fact]
    public void AtMost_Negative_Unsatisfiable()
    {
        var (cnf, inputs) = Inputs(3);

        Cardinality.AtMost(cnf, inputs, -1);

        ModelCounter.Count(cnf, inputs).Should().Be(0);
    }
}
