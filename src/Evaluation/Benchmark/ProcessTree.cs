using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace SGP.Evaluation.Benchmark;

/// <summary>Reads process trees and memory from <c>/proc</c>, so it works on Linux only.</summary>
internal static class ProcessTree
{
    /// <summary>Lists a process and all its descendants, every parent before its children.</summary>
    public static List<int> Snapshot(int root)
    {
        var children = new Dictionary<int, List<int>>();

        foreach (var dir in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(dir), NumberStyles.None, CultureInfo.InvariantCulture, out var pid))
                continue;

            if (ParentOf(pid) is { } parent)
            {
                if (!children.TryGetValue(parent, out var list))
                    children[parent] = list = [];

                list.Add(pid);
            }
        }

        var tree = new List<int> { root };

        for (var i = 0; i < tree.Count; i++)
            if (children.TryGetValue(tree[i], out var list))
                tree.AddRange(list);

        return tree;
    }

    /// <summary>Reads the resident memory and its peak for a process, in megabytes, or <see langword="null" /> if it has gone.</summary>
    public static (double Rss, double Peak)? Memory(int pid)
    {
        try
        {
            double rss = 0, peak = 0;

            foreach (var line in File.ReadLines($"/proc/{pid}/status"))
                if (line.StartsWith("VmRSS:", StringComparison.Ordinal))
                    rss = Kilobytes(line);
                else if (line.StartsWith("VmHWM:", StringComparison.Ordinal))
                    peak = Kilobytes(line);

            return (rss / 1024, peak / 1024);
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Kills a process and its descendants, children first so no orphan outlives its parent.</summary>
    public static void Kill(int root)
    {
        // A process may spawn between the snapshot and the kill, so repeat until no descendant is left.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var tree = Snapshot(root);

            if (tree.Count == 1)
                break;

            for (var i = tree.Count - 1; i > 0; i--)
                Stop(tree[i]);
        }

        Stop(root);
    }

    private static void Stop(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
        {
            // The process has already exited.
        }
    }

    private static int? ParentOf(int pid)
    {
        try
        {
            // Format: "pid (comm) state ppid ..."; comm may contain spaces and parentheses, so read after the last ')'.
            var stat = File.ReadAllText($"/proc/{pid}/stat");
            var fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ');

            return int.Parse(fields[1], CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is IOException or FormatException or ArgumentOutOfRangeException
                                      or IndexOutOfRangeException)
        {
            return null;
        }
    }

    private static double Kilobytes(string line)
    {
        return double.Parse(line.Split(':')[1].Replace("kB", "").Trim(), CultureInfo.InvariantCulture);
    }
}