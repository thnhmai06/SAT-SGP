using AwesomeAssertions;
using SGP.Solvers.Contracts;
using Xunit;

namespace SGP.Evaluation.Benchmark;

public class WireTests
{
    [Fact]
    public void WrittenReport_ReadBackEqual()
    {
        var report = new WireReport(SolveStatus.Satisfied, 1500, 2500, TestData.Rounds);
        var text = new StringWriter();

        Wire.Write(text, report);
        var read = Wire.Parse(text.ToString());

        read.Status.Should().Be(SolveStatus.Satisfied);
        read.PrepNanos.Should().Be(1500);
        read.SolveNanos.Should().Be(2500);
        read.Rounds.Should().BeEquivalentTo(TestData.Rounds);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("STATUS SAT\nPREP_NANOS 1")]
    [InlineData("STATUS MAYBE\nPREP_NANOS 1\nSOLVE_NANOS 1")]
    [InlineData("STATUS SAT\nPREP_NANOS -1\nSOLVE_NANOS 1")]
    public void IncompleteOrBadReport_Rejected(string text)
    {
        FluentActions.Invoking(() => Wire.Parse(text)).Should().Throw<FormatException>();
    }
}