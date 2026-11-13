namespace SGP.Solvers.Sat;

/// <summary>
///     A formula in conjunctive normal form. Variables are numbered from 1 and a negative literal is a negated
///     variable.
/// </summary>
internal sealed class Cnf
{
    private readonly List<int> _literals = [];

    /// <summary>The number of variables handed out.</summary>
    public int Variables { get; private set; }

    /// <summary>The number of clauses added.</summary>
    public int Clauses { get; private set; }

    /// <summary>Whether an empty clause was added, which makes the formula unsatisfiable by inspection.</summary>
    public bool Contradictory { get; private set; }

    /// <summary>Hands out a new variable.</summary>
    public int NewVariable()
    {
        return ++Variables;
    }

    /// <summary>Adds a clause. An empty clause makes the formula unsatisfiable.</summary>
    public void Add(ReadOnlySpan<int> clause)
    {
        foreach (var literal in clause)
            _literals.Add(literal);

        _literals.Add(0);
        Clauses++;
        Contradictory |= clause.IsEmpty;
    }

    /// <summary>Writes the formula in DIMACS format.</summary>
    public void Write(TextWriter writer)
    {
        writer.Write($"p cnf {Variables} {Clauses}\n");

        foreach (var literal in _literals)
        {
            writer.Write(literal);
            writer.Write(literal == 0 ? '\n' : ' ');
        }
    }
}