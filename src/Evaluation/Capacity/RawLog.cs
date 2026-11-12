using System.Globalization;
using System.Text;
using SGP.Domain;
using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

/// <summary>
///     The <c>raw.csv</c> file: one line per run, appended and flushed at once so an interrupted sweep loses at most
///     the run in progress.
/// </summary>
public sealed class RawLog
{
    private const string Header =
        "solver,g,p,w,n,expected,repetition,status,prep_s,solve_s,total_s,wall_s,overhead_s,peak_rss_tree_mb,peak_rss_max_proc_mb,exit_code,parallelism,detail";

    private readonly Lock gate = new();
    private readonly int parallelism;

    private readonly string path;
    private readonly List<RunRecord> records;

    /// <summary>Opens the log, reading the runs already saved and dropping a last line that was cut short.</summary>
    /// <param name="path">The file path.</param>
    /// <param name="parallelism">The number of runs made at the same time, written on every line.</param>
    public RawLog(string path, int parallelism)
    {
        this.path = path;
        this.parallelism = parallelism;
        records = Load(path);
    }

    /// <summary>The runs saved so far, in the order they were made.</summary>
    public IReadOnlyList<RunRecord> Records
    {
        get
        {
            lock (gate)
            {
                return [.. records];
            }
        }
    }

    /// <summary>Saves a run.</summary>
    public void Append(RunRecord record)
    {
        lock (gate)
        {
            using (var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                if (stream.Length == 0)
                    writer.WriteLine(Header);

                writer.WriteLine(Format(record));
            }

            records.Add(record with { Rounds = null });
        }
    }

    private string Format(RunRecord r)
    {
        var instance = r.Instance;
        var weeksTooMany = instance.Weeks > instance.MaxWeeks;

        return string.Join(',',
            r.Solver, instance.Groups, instance.GroupSize, instance.Weeks, instance.Players,
            weeksTooMany ? "UNSAT" : "", r.Repetition, r.Status.Name(),
            Number(r.PrepSeconds), Number(r.SolveSeconds), Number(r.TotalSeconds), Number(r.WallSeconds),
            Number(r.OverheadSeconds),
            Number(r.PeakRssTreeMb), Number(r.PeakRssMaxProcMb), r.ExitCode, parallelism, Quote(r.Detail));
    }

    private static string Number(double? value)
    {
        return value?.ToString("R", CultureInfo.InvariantCulture) ?? "";
    }

    private static string Quote(string text)
    {
        return '"' + text.Replace("\"", "\"\"").Replace('\n', ' ').Replace('\r', ' ') + '"';
    }

    private List<RunRecord> Load(string path)
    {
        var loaded = new List<RunRecord>();

        if (!File.Exists(path))
            return loaded;

        var lines = File.ReadAllLines(path);
        var damaged = false;

        // Only the last line can be cut short, by a crash during the write; a bad line elsewhere is a corrupt file and must show.
        for (var i = 1; i < lines.Length; i++)
            try
            {
                loaded.Add(Parse(lines[i]));
            }
            catch (Exception e) when (i == lines.Length - 1 &&
                                      e is FormatException or IndexOutOfRangeException or ArgumentOutOfRangeException)
            {
                // The line was cut short and its run will be made again.
                damaged = true;
            }

        // A cut line has no line break, so the next run would be written onto it; rewrite the file without it first.
        if (damaged || !File.ReadAllText(path).EndsWith('\n'))
            File.WriteAllLines(path, lines.Take(damaged ? lines.Length - 1 : lines.Length), new UTF8Encoding(false));

        return loaded;
    }

    private static RunRecord Parse(string line)
    {
        var f = Split(line);

        if (f.Count != 18)
            throw new FormatException($"Expected 18 fields, got {f.Count}.");

        return new RunRecord(
            f[0],
            new Instance(int.Parse(f[1], CultureInfo.InvariantCulture), int.Parse(f[2], CultureInfo.InvariantCulture),
                int.Parse(f[3], CultureInfo.InvariantCulture)),
            int.Parse(f[6], CultureInfo.InvariantCulture), RunStatusNames.Parse(f[7]),
            Optional(f[8]), Optional(f[9]), double.Parse(f[11], CultureInfo.InvariantCulture),
            double.Parse(f[13], CultureInfo.InvariantCulture), double.Parse(f[14], CultureInfo.InvariantCulture),
            int.Parse(f[15], CultureInfo.InvariantCulture), f[17]);

        double? Optional(string s)
        {
            return s.Length == 0 ? null : double.Parse(s, CultureInfo.InvariantCulture);
        }
    }

    private static List<string> Split(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else
            {
                field.Append(c);
            }
        }

        if (quoted)
            throw new FormatException("Unclosed quote.");

        fields.Add(field.ToString());

        return fields;
    }
}