using SGP.Domain;

namespace SGP.Solvers.Contracts;

/// <summary>A method that solves social golfer instances, for example CP, ILP or SAT.</summary>
public interface ISolver
{
    /// <summary>The short lowercase name used on the command line and in reports.</summary>
    string Name { get; }

    /// <summary>
    ///     Loads native libraries and checks licences. This is not timed, so the cost of starting the solver does not
    ///     count as preparation.
    /// </summary>
    void Initialize();

    /// <summary>Builds the model of an instance. The time this takes is reported as preparation time.</summary>
    /// <param name="instance">The instance to model.</param>
    /// <param name="threads">The number of threads the solver may use.</param>
    ISolverModel Build(Instance instance, int threads);
}