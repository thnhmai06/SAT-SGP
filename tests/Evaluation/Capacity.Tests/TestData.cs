using SGP.Domain;
using SGP.Evaluation.Benchmark;

namespace SGP.Evaluation.Capacity;

internal static class TestData
{
    public static RunRecord Run(string solver, int weeks, RunStatus status, int rep = 1, double total = 1,
        int groups = 2, int size = 2)
    {
        return new RunRecord(solver, new Instance(groups, size, weeks), rep, status,
            status.IsSolved() ? total / 4 : null, status.IsSolved() ? total * 3 / 4 : null, total + 0.5, 10, 8, 0, "");
    }

    /// <summary>A runner that answers from a script instead of starting processes, and remembers what it was asked.</summary>
    public sealed class ScriptedRunner(Func<RunRequest, RunStatus> answer) : IInstanceRunner
    {
        public List<RunRequest> Asked { get; } = [];

        public RunRecord Run(RunRequest request, CancellationToken cancel = default)
        {
            cancel.ThrowIfCancellationRequested();
            lock (Asked)
            {
                Asked.Add(request);
            }

            return TestData.Run(request.Solver, request.Instance.Weeks, answer(request), request.Repetition,
                groups: request.Instance.Groups, size: request.Instance.GroupSize);
        }
    }
}