using AwesomeAssertions;
using Xunit;

namespace SGP.Solvers.Common;

public class ExternalToolTests
{
    [Fact]
    public void Run_CollectsOutputAndExitCode()
    {
        var result = ExternalTool.Run("/bin/sh", ["-c", "echo hi; exit 3"], Timeout.InfiniteTimeSpan);

        result.ExitCode.Should().Be(3);
        result.Output.Trim().Should().Be("hi");
        result.TimedOut.Should().BeFalse();
    }

    [Fact]
    public void Run_PastTheLimit_KilledAndReported()
    {
        var result = ExternalTool.Run("/bin/sh", ["-c", "sleep 30"], TimeSpan.FromMilliseconds(300));

        result.TimedOut.Should().BeTrue();
        result.ExitCode.Should().Be(-1);
    }

    [Fact]
    public void Find_MissingProgram_Throws()
    {
        FluentActions.Invoking(() => ExternalTool.Find("SGP_NO_SUCH_VARIABLE", "no-such-program-xyz"))
            .Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Find_NameOnPath_Resolved()
    {
        ExternalTool.Find("SGP_NO_SUCH_VARIABLE", "sh").Should().EndWith("/sh");
    }
}
