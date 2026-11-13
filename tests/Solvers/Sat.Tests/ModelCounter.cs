namespace SGP.Solvers.Sat;

/// <summary>Counts the models of a formula by exhaustive search, independent of the encoder and of Kissat.</summary>
internal sealed class ModelCounter
{
    private readonly int[][] _clauses;
    private readonly bool _empty;
    private readonly List<int> _trail = [];
    private readonly sbyte[] _values;
    private readonly List<int>[] _watches;
    private int _head;

    private ModelCounter(Cnf cnf)
    {
        var text = new StringWriter();
        cnf.Write(text);

        var numbers = text.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1)
            .SelectMany(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Select(int.Parse).ToArray();
        var list = new List<int[]>();
        var clause = new List<int>();

        foreach (var number in numbers)
        {
            if (number != 0)
            {
                clause.Add(number);

                continue;
            }

            list.Add([.. clause]);
            clause.Clear();
        }

        _clauses = [.. list];
        _values = new sbyte[cnf.Variables + 1];
        _watches = [.. Enumerable.Range(0, 2 * cnf.Variables + 2).Select(_ => new List<int>())];

        for (var i = 0; i < _clauses.Length; i++)
        {
            var c = _clauses[i];

            if (c.Length == 0)
            {
                _empty = true;
            }
            else if (c.Length == 1)
            {
                _empty |= !Enqueue(c[0]);
            }
            else
            {
                _watches[Code(c[0])].Add(i);
                _watches[Code(c[1])].Add(i);
            }
        }

        _empty |= !Propagate();
    }

    /// <summary>Counts the distinct assignments of <paramref name="variables" /> that extend to a model of the formula.</summary>
    public static int Count(Cnf cnf, IReadOnlyList<int> variables)
    {
        var counter = new ModelCounter(cnf);

        return counter._empty ? 0 : counter.Count(variables, 0);
    }

    private static int Code(int literal)
    {
        return literal > 0 ? 2 * literal : -2 * literal + 1;
    }

    private int Value(int literal)
    {
        return literal > 0 ? _values[literal] : -_values[-literal];
    }

    private bool Enqueue(int literal)
    {
        if (Value(literal) != 0)
            return Value(literal) > 0;

        _values[Math.Abs(literal)] = (sbyte)(literal > 0 ? 1 : -1);
        _trail.Add(literal);

        return true;
    }

    private bool Propagate()
    {
        while (_head < _trail.Count)
        {
            var falsified = -_trail[_head++];
            var watching = _watches[Code(falsified)];

            for (var i = 0; i < watching.Count;)
            {
                var clause = _clauses[watching[i]];

                if (clause[0] == falsified)
                    (clause[0], clause[1]) = (clause[1], clause[0]);

                if (Value(clause[0]) > 0)
                {
                    i++;

                    continue;
                }

                var moved = false;

                for (var k = 2; k < clause.Length && !moved; k++)
                {
                    if (Value(clause[k]) < 0)
                        continue;

                    (clause[1], clause[k]) = (clause[k], clause[1]);
                    _watches[Code(clause[1])].Add(watching[i]);
                    watching[i] = watching[^1];
                    watching.RemoveAt(watching.Count - 1);
                    moved = true;
                }

                if (moved)
                    continue;

                if (!Enqueue(clause[0]))
                    return false;

                i++;
            }
        }

        return true;
    }

    private void Undo(int mark)
    {
        for (var i = mark; i < _trail.Count; i++)
            _values[Math.Abs(_trail[i])] = 0;

        _trail.RemoveRange(mark, _trail.Count - mark);
        _head = mark;
    }

    private int Count(IReadOnlyList<int> variables, int from)
    {
        while (from < variables.Count && _values[variables[from]] != 0)
            from++;

        if (from == variables.Count)
            return Satisfiable() ? 1 : 0;

        var total = 0;

        foreach (var literal in new[] { variables[from], -variables[from] })
        {
            var mark = _trail.Count;

            if (Enqueue(literal) && Propagate())
                total += Count(variables, from + 1);

            Undo(mark);
        }

        return total;
    }

    private bool Satisfiable()
    {
        var variable = Array.IndexOf(_values, (sbyte)0, 1);

        if (variable < 0)
            return true;

        foreach (var literal in new[] { variable, -variable })
        {
            var mark = _trail.Count;
            var found = Enqueue(literal) && Propagate() && Satisfiable();

            Undo(mark);

            if (found)
                return true;
        }

        return false;
    }
}