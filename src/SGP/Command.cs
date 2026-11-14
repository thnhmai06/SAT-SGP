using System.Globalization;
using SGP.Domain;

namespace SGP;

/// <summary>What the program was asked to do.</summary>
internal abstract record Command
{
    /// <summary>The longest one run may take unless the caller says otherwise.</summary>
    public const int DefaultTimeoutSeconds = 300;

    public const string Usage = """
                                Usage:
                                  sgp                                          open the interactive form
                                  sgp solve <g> <p> <w> [cp|ilp|sat ...] [--timeout S]
                                  sgp solve <list-file> [cp|ilp|sat ...] [--timeout S]
                                  sgp capacity <out-dir> [cp|ilp|sat ...] [--timeout S] [--parallel N]

                                solve     solves one instance (g groups of p players, w weeks), or each g-p-w line of a file, and prints the metrics of each solver.
                                capacity  sweeps weeks for every group/size pair to find the most each solver manages; continues a saved run in <out-dir>.
                                --timeout S is whole seconds per run; 0 or less means no limit.
                                Defaults: all solvers, --timeout 300, --parallel 1 (more than 1 disturbs the timings).
                                """;

    /// <summary>Parses command-line arguments.</summary>
    /// <returns>The command, or a message saying what was wrong.</returns>
    public static (Command? Command, string? Error) Parse(string[] args)
    {
        try
        {
            return (args[0] switch
            {
                "worker" when args.Length == 7 => new Worker(Known(args[1]), Parse(args[2], args[3], args[4]),
                    Seconds(args[5]), Int(args[6])),
                "solve" => ParseSolve(args[1..]),
                "capacity" => ParseCapacity(args[1..]),
                _ => throw new FormatException($"Unknown command '{args[0]}'.")
            }, null);
        }
        catch (Exception e) when (e is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            return (null, e is IndexOutOfRangeException ? "Missing arguments." : e.Message);
        }
    }

    private static Solve ParseSolve(string[] args)
    {
        var (positional, options) = Split(args);

        var listed = positional.Count >= 1 && File.Exists(positional[0]);

        if (!listed && positional.Count < 3)
            throw new FormatException("solve needs <g> <p> <w> or <list-file>.");

        List<Instance> instances = listed
            ? [.. File.ReadLines(positional[0]).Select(line => line.Trim()).Where(line => line.Length > 0)
                .Select(ParseLine)]
            : [Parse(positional[0], positional[1], positional[2])];
        var command = new Solve(instances, Names(positional.Skip(listed ? 1 : 3)),
            Option(options, "timeout", DefaultTimeoutSeconds, Seconds));

        return NoOtherOptions(options, command);
    }

    private static Capacity ParseCapacity(string[] args)
    {
        var (positional, options) = Split(args);

        if (positional.Count < 1)
            throw new FormatException("capacity needs <out-dir>.");

        var command = new Capacity(positional[0], Names(positional.Skip(1)),
            Option(options, "timeout", DefaultTimeoutSeconds, Seconds), Option(options, "parallel", 1));

        return NoOtherOptions(options, command);
    }

    private static (List<string> Positional, Dictionary<string, string> Options) Split(string[] args)
    {
        var positional = new List<string>();
        var options = new Dictionary<string, string>();

        for (var i = 0; i < args.Length; i++)
            if (!args[i].StartsWith("--", StringComparison.Ordinal))
                positional.Add(args[i]);
            else if (i + 1 < args.Length)
                options[args[i][2..]] = args[++i];
            else
                throw new FormatException($"{args[i]} needs a value.");

        return (positional, options);
    }

    private static T NoOtherOptions<T>(Dictionary<string, string> options, T command)
    {
        return options.Count == 0 ? command : throw new FormatException($"Unknown option --{options.Keys.First()}.");
    }

    private static int Option(Dictionary<string, string> options, string name, int fallback,
        Func<string, int>? parse = null)
    {
        options.Remove(name, out var value);

        return value is null ? fallback : (parse ?? Int)(value);
    }

    // A timeout may be zero or negative, which means no limit.
    private static int Seconds(string text)
    {
        return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n)
            ? n
            : throw new FormatException($"'{text}' is not a whole number.");
    }

    private static List<string> Names(IEnumerable<string> names)
    {
        var enumerable = names as string[] ?? names.ToArray();
        return enumerable.Length != 0 ? [.. enumerable.Select(Known).Distinct()] : [.. Registry.Names];
    }

    private static string Known(string name)
    {
        return Registry.Find(name) is null
            ? throw new FormatException($"Unknown solver '{name}'. Choose from {string.Join(", ", Registry.Names)}.")
            : name;
    }

    private static Instance Parse(string groups, string size, string weeks)
    {
        return new Instance(Int(groups), Int(size), Int(weeks));
    }

    // One instance of a list file, written g-p-w.
    private static Instance ParseLine(string line)
    {
        var parts = line.Split('-');

        return parts.Length == 3
            ? Parse(parts[0], parts[1], parts[2])
            : throw new FormatException($"'{line}' is not g-p-w.");
    }

    private static int Int(string text)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0
            ? n
            : throw new FormatException($"'{text}' is not a positive whole number.");
    }

    /// <summary>Solve instances one after the other with some solvers and report the metrics of each run.</summary>
    public sealed record Solve(IReadOnlyList<Instance> Instances, IReadOnlyList<string> Solvers, int TimeoutSeconds)
        : Command;

    /// <summary>Sweep the grid to find the largest weeks each solver manages.</summary>
    public sealed record Capacity(string OutDir, IReadOnlyList<string> Solvers, int TimeoutSeconds, int Parallelism)
        : Command;

    /// <summary>The child-process side of a run: print the report of one solve to stdout.</summary>
    public sealed record Worker(string Solver, Instance Instance, int TimeoutSeconds, int Threads) : Command;
}