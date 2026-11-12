using SGP.Solvers.Contracts;
using SGP.Solvers.Cp;
using SGP.Solvers.Ilp;
using SGP.Solvers.Sat;

namespace SGP;

/// <summary>Every solver the program can run.</summary>
internal static class Registry
{
    private static readonly ISolver[] Solvers = [new CpSolver(), new IlpSolver(), new SatSolver()];

    /// <summary>The solver names in their usual order.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. Solvers.Select(s => s.Name)];

    /// <summary>Finds a solver by name, or <see langword="null" /> if there is none.</summary>
    public static ISolver? Find(string name)
    {
        return Solvers.FirstOrDefault(s => s.Name == name);
    }
}