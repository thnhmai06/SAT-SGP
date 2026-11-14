using SGP.Evaluation.Benchmark;

namespace SGP;

/// <summary>Makes each run of a <see cref="ProcessRunner" /> while a <see cref="LiveView" /> shows it.</summary>
/// <remarks>The view draws one run at a time, so the runs must not overlap.</remarks>
internal sealed class LiveRunner(ProcessRunner inner, LiveView view) : IInstanceRunner
{
    /// <inheritdoc />
    public RunRecord Run(RunRequest request, CancellationToken cancel = default)
    {
        var instance = request.Instance;
        var title = $"{instance.Groups}-{instance.GroupSize}-{instance.Weeks}  solver {request.Solver}  " +
                    $"run {request.Repetition}";

        return view.Show(title, request.Timeout, inner.LogFile(request), () => inner.Run(request, cancel));
    }
}
