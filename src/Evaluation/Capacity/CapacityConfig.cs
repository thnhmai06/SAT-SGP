using System.Runtime.InteropServices;
using System.Text.Json;
using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>
///     The settings a capacity run was started with. A run saved in a folder can only be continued with the same
///     settings.
/// </summary>
/// <param name="TimeoutSeconds">The limit for one run in seconds. Zero or less means no limit.</param>
/// <param name="Reps">The number of repeats of an instance the first run of which was solved.</param>
/// <param name="Threads">The number of threads each solver may use.</param>
/// <param name="Parallelism">
///     The number of runs made at the same time. Above 1 the timings are disturbed by the runs
///     sharing the machine.
/// </param>
/// <param name="Pairs">The (groups, group size) pairs swept.</param>
public sealed record CapacityConfig(
    int TimeoutSeconds,
    int Reps,
    int Threads,
    int Parallelism,
    IReadOnlyList<(int Groups, int GroupSize)> Pairs)
{
    /// <summary>
    ///     The settings of a full run: 5 minutes, 3 repeats, 1 thread, one run at a time, groups 2 to 8 by group size 2
    ///     to 5.
    /// </summary>
    public static CapacityConfig Default { get; } = new(300, 3, 1, 1,
        [.. from groups in Enumerable.Range(2, 7) from size in Enumerable.Range(2, 4) select (groups, size)]);

    /// <summary>The limit for one run.</summary>
    public TimeSpan Timeout => TimeLimit.FromSeconds(TimeoutSeconds);

    /// <summary>Checks whether another configuration sweeps the same way, so saved runs of both are comparable.</summary>
    public bool SameAs(CapacityConfig other)
    {
        return Timeout == other.Timeout && Reps == other.Reps && Threads == other.Threads &&
               Parallelism == other.Parallelism && Pairs.SequenceEqual(other.Pairs);
    }
}

/// <summary>Reads and writes <c>metadata.json</c>, which records the settings and the machine of a capacity run.</summary>
public static class Metadata
{
    /// <summary>The file name inside the output folder.</summary>
    public const string FileName = "metadata.json";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>Saves the settings the first time, or checks them against the saved ones when the folder is continued.</summary>
    /// <exception cref="InvalidOperationException">The folder holds a run made with other settings.</exception>
    public static void Ensure(string outDir, CapacityConfig config)
    {
        Directory.CreateDirectory(outDir);
        var path = Path.Combine(outDir, FileName);

        if (File.Exists(path))
        {
            var saved = Read(path);

            if (!saved.SameAs(config))
                throw new InvalidOperationException(
                    $"{path} holds a run with other settings (timeout {saved.TimeoutSeconds}s, reps {saved.Reps}, threads {saved.Threads}, parallelism {saved.Parallelism}). Use another folder or the same settings.");

            return;
        }

        var document = new
        {
            config.TimeoutSeconds,
            config.Reps,
            config.Threads,
            config.Parallelism,
            Pairs = config.Pairs.Select(p => $"{p.Groups}-{p.GroupSize}").ToArray(),
            Machine = Environment.MachineName,
            Os = RuntimeInformation.OSDescription,
            Cpus = Environment.ProcessorCount,
            Runtime = RuntimeInformation.FrameworkDescription,
            StartedAt = DateTimeOffset.Now
        };

        File.WriteAllText(path, JsonSerializer.Serialize(document, Json));
    }

    private static CapacityConfig Read(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        return new CapacityConfig(
            root.GetProperty("TimeoutSeconds").GetInt32(),
            root.GetProperty("Reps").GetInt32(),
            root.GetProperty("Threads").GetInt32(),
            root.GetProperty("Parallelism").GetInt32(),
            [
                .. root.GetProperty("Pairs").EnumerateArray().Select(e => e.GetString()!.Split('-'))
                    .Select(p => (int.Parse(p[0]), int.Parse(p[1])))
            ]);
    }
}