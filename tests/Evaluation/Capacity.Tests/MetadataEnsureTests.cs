using AwesomeAssertions;
using Xunit;

namespace SGP.Evaluation.Capacity;

public sealed class MetadataEnsureTests : IDisposable
{
    private readonly string dir = Directory.CreateTempSubdirectory("sgp-meta-").FullName;

    public void Dispose()
    {
        Directory.Delete(dir, true);
    }

    [Fact]
    public void SameSettings_Continued()
    {
        Metadata.Ensure(dir, CapacityConfig.Default);

        FluentActions.Invoking(() => Metadata.Ensure(dir, CapacityConfig.Default)).Should().NotThrow();
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(-1, 0)]
    [InlineData(-5, -9)]
    public void NoLimitSpelledDifferently_Continued(int first, int second)
    {
        Metadata.Ensure(dir, CapacityConfig.Default with { TimeoutSeconds = first });

        FluentActions.Invoking(() => Metadata.Ensure(dir, CapacityConfig.Default with { TimeoutSeconds = second }))
            .Should().NotThrow();
    }

    [Fact]
    public void NoLimitThenLimit_Refused()
    {
        Metadata.Ensure(dir, CapacityConfig.Default with { TimeoutSeconds = 0 });

        FluentActions.Invoking(() => Metadata.Ensure(dir, CapacityConfig.Default)).Should()
            .Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData(5, 3, 1)]
    [InlineData(300, 2, 1)]
    [InlineData(300, 3, 2)]
    public void OtherSettings_Refused(int timeout, int reps, int parallelism)
    {
        Metadata.Ensure(dir, CapacityConfig.Default);

        FluentActions.Invoking(() => Metadata.Ensure(dir,
                CapacityConfig.Default with { TimeoutSeconds = timeout, Reps = reps, Parallelism = parallelism }))
            .Should().Throw<InvalidOperationException>();
    }
}