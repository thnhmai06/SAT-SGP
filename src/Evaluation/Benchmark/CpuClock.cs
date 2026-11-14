using System.Runtime.InteropServices;

namespace SGP.Evaluation.Benchmark;

/// <summary>
///     The CPU time this process and its finished child processes have used, user and system together. A solver that
///     runs as a child process, such as Kissat, counts once it has exited and been waited for.
/// </summary>
internal static partial class CpuClock
{
    private const int Self = 0;
    private const int Children = -1;

    /// <summary>Reads the CPU time used so far.</summary>
    public static TimeSpan Now()
    {
        return Read(Self) + Read(Children);
    }

    private static TimeSpan Read(int who)
    {
        if (GetRusage(who, out var usage) != 0)
            throw new InvalidOperationException($"getrusage failed with error {Marshal.GetLastPInvokeError()}.");

        var micros = (usage.UserSeconds + usage.SystemSeconds) * 1_000_000 + usage.UserMicros + usage.SystemMicros;

        return TimeSpan.FromMicroseconds(micros);
    }

    [LibraryImport("libc", EntryPoint = "getrusage", SetLastError = true)]
    private static partial int GetRusage(int who, out Usage usage);

    // struct rusage on 64-bit Linux: two timevals, then fourteen longs this class does not read.
    [StructLayout(LayoutKind.Sequential)]
    private struct Usage
    {
        public long UserSeconds;
        public long UserMicros;
        public long SystemSeconds;
        public long SystemMicros;
        private readonly long _1, _2, _3, _4, _5, _6, _7, _8, _9, _10, _11, _12, _13, _14;
    }
}
