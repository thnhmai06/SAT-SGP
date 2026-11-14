using AwesomeAssertions;
using Xunit;

namespace SGP.Evaluation.Benchmark;

public sealed class ProcessLauncherRunTests : IDisposable
{
    private readonly string dir = Directory.CreateTempSubdirectory("sgp-launch-").FullName;

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    [Fact]
    public void Child_LeadsItsOwnSession()
    {
        // A Ctrl+C in the terminal goes to the foreground session, so a child in its own session is not cut short by it.
        var spec = new LaunchSpec("/bin/sh", ["-c", "echo $(cut -d' ' -f6 /proc/$$/stat) $$"]);

        ProcessLauncher.Run(spec, Path.Combine(dir, "o"), Path.Combine(dir, "e"), TimeSpan.FromSeconds(10),
            TestContext.Current.CancellationToken);

        var ids = File.ReadAllText(Path.Combine(dir, "o")).Split(' ', StringSplitOptions.TrimEntries);
        ids[0].Should().Be(ids[1]);
    }

    [Fact]
    public void ChildOutput_GoesToTheFiles()
    {
        var spec = new LaunchSpec("/bin/sh", ["-c", "echo out; echo err >&2; exit 4"]);

        var result = ProcessLauncher.Run(spec, Path.Combine(dir, "o"), Path.Combine(dir, "e"), TimeSpan.FromSeconds(10),
            TestContext.Current.CancellationToken);

        result.ExitCode.Should().Be(4);
        File.ReadAllText(Path.Combine(dir, "o")).Trim().Should().Be("out");
        File.ReadAllText(Path.Combine(dir, "e")).Trim().Should().Be("err");
    }

    [Fact]
    public void Environment_ReachesTheChild()
    {
        var spec = new LaunchSpec("/bin/sh", ["-c", "echo $SGP_LOG"],
            new Dictionary<string, string> { ["SGP_LOG"] = "here" });

        ProcessLauncher.Run(spec, Path.Combine(dir, "o"), Path.Combine(dir, "e"), TimeSpan.FromSeconds(10),
            TestContext.Current.CancellationToken);

        File.ReadAllText(Path.Combine(dir, "o")).Trim().Should().Be("here");
    }
}
