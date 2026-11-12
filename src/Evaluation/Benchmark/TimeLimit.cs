namespace SGP.Evaluation.Benchmark;

/// <summary>
///     Turns the whole-second timeout of the command line into a limit. A timeout that is not a positive number means
///     no limit.
/// </summary>
public static class TimeLimit
{
    /// <summary>
    ///     Gets the limit for a number of seconds: that long when positive, otherwise
    ///     <see cref="Timeout.InfiniteTimeSpan" />.
    /// </summary>
    public static TimeSpan FromSeconds(int seconds)
    {
        return seconds > 0 ? TimeSpan.FromSeconds(seconds) : Timeout.InfiniteTimeSpan;
    }

    /// <summary>Gets the whole seconds of a limit, rounded up, or 0 for no limit.</summary>
    public static int ToSeconds(TimeSpan limit)
    {
        return limit.IsUnlimited() ? 0 : (int)Math.Ceiling(limit.TotalSeconds);
    }

    /// <summary>Checks whether a limit is <see cref="Timeout.InfiniteTimeSpan" />.</summary>
    public static bool IsUnlimited(this TimeSpan limit)
    {
        return limit == Timeout.InfiniteTimeSpan;
    }
}