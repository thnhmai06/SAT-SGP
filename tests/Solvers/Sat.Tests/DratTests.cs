using AwesomeAssertions;
using SGP.Solvers.Common;
using Xunit;

namespace SGP.Solvers.Sat;

public class DratTests : IDisposable
{
    private readonly string _cnf = Path.GetTempFileName();
    private readonly string _proof = Path.GetTempFileName();

    public void Dispose()
    {
        File.Delete(_cnf);
        File.Delete(_proof);
    }

    private static string? Program()
    {
        try
        {
            return ExternalTool.Find("SGP_DRAT_TRIM", "drat-trim");
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    // Variable 3 is free, so the lemma "1" follows by unit propagation and the lemma "3" does not.
    private bool Verify(params int[][] lemmas)
    {
        var program = Program();
        Assert.SkipWhen(program is null, "drat-trim is not installed");

        // x1 or x2, and every other combination of x1 and x2 is forbidden: unsatisfiable.
        File.WriteAllText(_cnf, "p cnf 3 4\n1 2 0\n-1 2 0\n1 -2 0\n-1 -2 0\n");
        File.WriteAllBytes(_proof, [.. lemmas.SelectMany(Binary)]);

        return Drat.Verify(program!, _cnf, _proof, TimeSpan.FromSeconds(10));
    }

    // Binary DRAT: 'a', each literal as 2 * variable + (negative ? 1 : 0) in a variable-length integer, then 0.
    private static IEnumerable<byte> Binary(int[] clause)
    {
        yield return (byte)'a';

        foreach (var literal in clause.Select(l => 2 * Math.Abs(l) + (l < 0 ? 1 : 0)))
            yield return (byte)literal;

        yield return 0;
    }

    [Fact]
    public void Verify_CorrectProof_Verified()
    {
        Verify([1], []).Should().BeTrue();
    }

    [Fact]
    public void Verify_LemmaThatDoesNotFollow_NotVerified()
    {
        Verify([3], []).Should().BeFalse();
    }

    [Fact]
    public void Verify_EmptyProof_NotVerified()
    {
        Verify().Should().BeFalse();
    }
}