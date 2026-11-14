using AwesomeAssertions;
using Xunit;

namespace SGP.Solvers.Sat;

public class CounterTests
{
    private static int Choose(int n, int k)
    {
        return Enumerable.Range(1, k).Aggregate(1, (acc, i) => acc * (n - k + i) / i);
    }

    public static TheoryData<int, int> Sizes()
    {
        var data = new TheoryData<int, int>();

        for (var n = 2; n <= 8; n++)
        for (var p = 1; p < n; p++)
            data.Add(n, p);

        return data;
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Exactly_AllowsOnlyTheSubsetsOfThatSize(int n, int p)
    {
        var cnf = new Cnf();
        int[] inputs = [.. Enumerable.Range(0, n).Select(_ => cnf.NewVariable())];

        Counter.Exactly(cnf, inputs, p);

        ModelCounter.Count(cnf, inputs).Should().Be(Choose(n, p));
        // The counter variables follow from the inputs, so the formula has no more models than the subsets.
        ModelCounter.Count(cnf, [.. Enumerable.Range(1, cnf.Variables)]).Should().Be(Choose(n, p));
    }

    [Fact]
    public void Exactly_UsesThePaperVariableCount()
    {
        var cnf = new Cnf();
        int[] inputs = [.. Enumerable.Range(0, 9).Select(_ => cnf.NewVariable())];

        Counter.Exactly(cnf, inputs, 3);

        // p(n - 1) - p(p - 1) / 2 counter variables.
        (cnf.Variables - 9).Should().Be(3 * 8 - 3);
    }
}
