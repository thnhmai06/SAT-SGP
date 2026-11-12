namespace SGP.Evaluation.Capacity;

/// <summary>Plain statistics over small samples.</summary>
internal static class Stats
{
    /// <summary>The middle value, or the mean of the two middle values; <see langword="null" /> for an empty sample.</summary>
    public static double? Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();

        return sorted.Length == 0 ? null : (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    /// <summary>The spread between the quartiles, found by linear interpolation; <see langword="null" /> for an empty sample.</summary>
    public static double? Iqr(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();

        return sorted.Length == 0 ? null : Quantile(sorted, 0.75) - Quantile(sorted, 0.25);
    }

    /// <summary>The standard deviation relative to the mean; <see langword="null" /> for fewer than two values or a zero mean.</summary>
    public static double? Cv(IReadOnlyCollection<double> values)
    {
        if (values.Count < 2)
            return null;

        var mean = values.Average();

        return mean == 0 ? null : Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Count - 1)) / mean;
    }

    private static double Quantile(double[] sorted, double q)
    {
        var position = q * (sorted.Length - 1);
        var low = (int)Math.Floor(position);
        var high = (int)Math.Ceiling(position);

        return sorted[low] + (sorted[high] - sorted[low]) * (position - low);
    }
}