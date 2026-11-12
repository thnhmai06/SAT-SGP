using System.Globalization;
using SGP.Solvers.Contracts;

namespace SGP.Evaluation.Benchmark;

/// <summary>What a worker prints to stdout and the harness reads back.</summary>
/// <param name="Status">What the solver concluded.</param>
/// <param name="PrepNanos">The model-building time in nanoseconds.</param>
/// <param name="SolveNanos">The solving time in nanoseconds.</param>
/// <param name="Rounds">The schedule: per round, per group, the player ids.</param>
public sealed record WireReport(SolveStatus Status, long PrepNanos, long SolveNanos, IReadOnlyList<int[][]> Rounds)
{
    /// <summary>Preparation plus solving.</summary>
    public TimeSpan Total => TimeSpan.FromTicks((PrepNanos + SolveNanos) / 100);
}

/// <summary>
///     The text format between a worker and the harness: <c>STATUS</c>, <c>PREP_NANOS</c>, <c>SOLVE_NANOS</c>, then
///     one <c>ROUND</c> line per round.
/// </summary>
public static class Wire
{
    private static readonly Dictionary<SolveStatus, string> StatusNames = new()
    {
        [SolveStatus.Satisfied] = "SAT",
        [SolveStatus.Unsatisfied] = "UNSAT",
        [SolveStatus.Unknown] = "UNKNOWN"
    };

    /// <summary>Writes a report.</summary>
    public static void Write(TextWriter writer, WireReport report)
    {
        writer.WriteLine($"STATUS {StatusNames[report.Status]}");
        writer.WriteLine($"PREP_NANOS {report.PrepNanos}");
        writer.WriteLine($"SOLVE_NANOS {report.SolveNanos}");

        foreach (var round in report.Rounds)
            writer.WriteLine($"ROUND {string.Join('|', round.Select(group => string.Join(' ', group)))}");
    }

    /// <summary>Reads a report.</summary>
    /// <exception cref="FormatException">The text is not a complete report.</exception>
    public static WireReport Parse(string text)
    {
        SolveStatus? status = null;
        long? prep = null, solve = null;
        var rounds = new List<int[][]>();

        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var space = line.IndexOf(' ');
            var key = space < 0 ? line : line[..space];
            var value = space < 0 ? "" : line[(space + 1)..].Trim();

            switch (key)
            {
                case "STATUS":
                    status = StatusNames.Where(pair => pair.Value == value).Select(pair => (SolveStatus?)pair.Key)
                        .FirstOrDefault() ?? throw new FormatException($"Unknown STATUS '{value}'.");
                    break;
                case "PREP_NANOS":
                    prep = Nanos(value);
                    break;
                case "SOLVE_NANOS":
                    solve = Nanos(value);
                    break;
                case "ROUND":
                    rounds.Add(value.Split('|').Select(group =>
                        group.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Id).ToArray()).ToArray());
                    break;
            }
        }

        return new WireReport(
            status ?? throw new FormatException("Missing STATUS."),
            prep ?? throw new FormatException("Missing PREP_NANOS."),
            solve ?? throw new FormatException("Missing SOLVE_NANOS."),
            rounds);

        static long Nanos(string value)
        {
            return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= 0
                ? n
                : throw new FormatException($"Bad nanoseconds '{value}'.");
        }

        static int Id(string value)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
                ? n
                : throw new FormatException($"Bad player id '{value}'.");
        }
    }
}