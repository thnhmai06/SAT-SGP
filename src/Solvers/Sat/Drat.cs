using SGP.Solvers.Common;

namespace SGP.Solvers.Sat;

/// <summary>Checks a DRAT proof of unsatisfiability with the drat-trim program.</summary>
internal static class Drat
{
    /// <summary>
    ///     Checks that the binary proof at <paramref name="proofPath" /> refutes the formula at <paramref name="cnfPath" />.
    ///     Only a line <c>s VERIFIED</c> counts, so a failed check, a timeout and a crash all answer no.
    /// </summary>
    public static bool Verify(string program, string cnfPath, string proofPath, TimeSpan timeLimit)
    {
        var seconds = timeLimit == Timeout.InfiniteTimeSpan
            ? 0
            : Math.Max(1, (int)Math.Ceiling(timeLimit.TotalSeconds));
        string[] args = seconds > 0 ? [cnfPath, proofPath, "-i", "-t", seconds.ToString()] : [cnfPath, proofPath, "-i"];
        var kill = seconds > 0 ? TimeSpan.FromSeconds(seconds + 2) : Timeout.InfiniteTimeSpan;
        var result = ExternalTool.Run(program, args, kill);

        return !result.TimedOut && result.Output.Split('\n').Any(line => line.Trim() == "s VERIFIED");
    }
}