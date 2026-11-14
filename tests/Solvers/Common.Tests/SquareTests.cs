using AwesomeAssertions;
using Xunit;

namespace SGP.Solvers.Common;

public class SquareTests
{
    // Table 4 of Liu, Löffler and Hofstedt, groups counted from 1.
    private static readonly int[][] Thirteen =
    [
        [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13],
        [2, 13, 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12],
        [3, 1, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 2],
        [4, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 2, 1],
        [5, 4, 6, 7, 8, 9, 10, 11, 12, 13, 2, 1, 3],
        [6, 5, 7, 8, 9, 10, 11, 12, 13, 2, 1, 3, 4],
        [7, 6, 8, 9, 10, 11, 12, 13, 2, 1, 3, 4, 5],
        [8, 7, 9, 10, 11, 12, 13, 2, 1, 3, 4, 5, 6],
        [9, 8, 10, 11, 12, 13, 2, 1, 3, 4, 5, 6, 7],
        [10, 9, 11, 12, 13, 2, 1, 3, 4, 5, 6, 7, 8],
        [11, 10, 12, 13, 2, 1, 3, 4, 5, 6, 7, 8, 9],
        [12, 11, 13, 2, 1, 3, 4, 5, 6, 7, 8, 9, 10],
        [13, 12, 2, 1, 3, 4, 5, 6, 7, 8, 9, 10, 11]
    ];

    [Fact]
    public void Liu_ThirteenIsTheTableOfThePaper()
    {
        Square.Liu(13).Should().BeEquivalentTo(Thirteen.Select(row => row.Select(v => v - 1).ToArray()),
            options => options.WithStrictOrdering());
    }

    [Fact]
    public void Liu_ElevenIsASymmetricLatinSquareWithDistinctDiagonal()
    {
        var square = Square.Liu(11);

        for (var r = 0; r < 11; r++)
        {
            square[r].Distinct().Should().HaveCount(11);
            Enumerable.Range(0, 11).Select(c => square[c][r]).Should().Equal(square[r]);
        }

        Enumerable.Range(0, 11).Select(d => square[d][d]).Distinct().Should().HaveCount(11);
        square[1].Should().Equal(1, 10, 0, 2, 3, 4, 5, 6, 7, 8, 9);
    }
}
