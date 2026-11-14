using Gurobi;
using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Ilp;

/// <summary>
///     The NSE constraints of Kieu, Nguyen and To as a Gurobi feasibility model. <c>x[l][i, k]</c> is 1 when player
///     <c>i</c> is in group <c>k</c> in week <c>l</c>; each player is in one group (1) and each group holds <c>p</c>
///     players; <c>z = x[l][i, k] AND x[l][j, k]</c> says the pair meets there, and each pair meets at most once (10).
///     Fixed placements are variable bounds, and Liu's other constraints are rows.
/// </summary>
internal sealed class NseModel : ISolverModel
{
    private readonly GRBEnv _env;
    private readonly Layout _layout;
    private readonly GRBModel _model;
    private readonly GRBVar[][,] _x;

    /// <param name="instance">The instance to solve.</param>
    /// <param name="threads">The number of threads Gurobi may use.</param>
    public NseModel(Instance instance, int threads)
    {
        _layout = new Layout(instance);
        var (n, g, p, w) = (_layout.Players, _layout.Groups, _layout.GroupSize, _layout.Weeks);
        _env = new GRBEnv(true);
        // Gurobi writes its log straight to the run's log file, never to stdout, which carries the report.
        _env.Set(GRB.IntParam.LogToConsole, 0);

        if (SolverLog.Path is { } log)
            _env.Set(GRB.StringParam.LogFile, log);
        else
            _env.Set(GRB.IntParam.OutputFlag, 0);

        _env.Start();
        _model = new GRBModel(_env);
        _model.Parameters.Threads = threads;
        _x = new GRBVar[w][,];

        for (var l = 0; l < w; l++)
        {
            _x[l] = new GRBVar[n, g];

            for (var i = 0; i < n; i++)
            {
                var placed = _layout.Fixed(l, i);

                for (var k = 0; k < g; k++)
                {
                    var (low, high) = placed is null ? (0, 1) : placed == k ? (1, 1) : (0, 0);
                    _x[l][i, k] = _model.AddVar(low, high, 0, GRB.BINARY, "");
                }
            }
        }

        for (var l = 0; l < w; l++)
        {
            for (var i = 0; i < n; i++)
                _model.AddConstr(Sum(Enumerable.Range(0, g).Select(k => _x[l][i, k])) == 1, "");

            for (var k = 0; k < g; k++)
                _model.AddConstr(Sum(Enumerable.Range(0, n).Select(i => _x[l][i, k])) == p, "");
        }

        if (w >= 2)
            AddPairings();

        AddShared();
    }

    public SolveOutcome Solve(TimeSpan timeLimit)
    {
        if (timeLimit != Timeout.InfiniteTimeSpan)
            _model.Parameters.TimeLimit = Math.Max(0, timeLimit.TotalSeconds);

        _model.Optimize();

        return _model.Status switch
        {
            _ when _model.SolCount > 0 => new SolveOutcome(SolveStatus.Satisfied, Decode()),
            GRB.Status.INFEASIBLE or GRB.Status.INF_OR_UNBD when !_layout.Conjectural =>
                new SolveOutcome(SolveStatus.Unsatisfied),
            _ => new SolveOutcome(SolveStatus.Unknown)
        };
    }

    public void Dispose()
    {
        _model.Dispose();
        _env.Dispose();
    }

    private static GRBLinExpr Sum(IEnumerable<GRBVar> vars)
    {
        var sum = new GRBLinExpr();

        foreach (var v in vars)
            sum.AddTerm(1, v);

        return sum;
    }

    private void AddPairings()
    {
        var (n, g, w) = (_layout.Players, _layout.Groups, _layout.Weeks);

        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            var meetings = new GRBLinExpr();

            for (var l = 0; l < w; l++)
            for (var k = 0; k < g; k++)
            {
                var z = _model.AddVar(0, 1, 0, GRB.BINARY, "");
                _model.AddGenConstrAnd(z, [_x[l][i, k], _x[l][j, k]], "");
                meetings.AddTerm(1, z);
            }

            // Not "exactly once" when every pair must meet: measured, it made Gurobi about three times slower on 5-3-7.
            _model.AddConstr(meetings <= 1, "");
        }
    }

    // The constraints the layout shares: cells in different groups, cells in the same group, and table rows, where the
    // group of the first cell picks the row.
    private void AddShared()
    {
        var g = _layout.Groups;

        // A set of exactly g cells in different groups fills every group once.
        foreach (var cells in _layout.Different)
            for (var k = 0; k < g; k++)
            {
                var filled = Sum(cells.Select(cell => X(cell, k)));
                _model.AddConstr(cells.Length == g ? filled == 1 : filled <= 1, "");
            }

        foreach (var (a, b) in _layout.Same)
            for (var k = 0; k < g; k++)
                _model.AddConstr(X(a, k) == X(b, k), "");

        foreach (var table in _layout.Tables)
        {
            var first = table.Cells[0];
            _model.AddConstr(Sum(table.Rows.Select(row => X(first, row[0]))) >= 1, "");

            foreach (var row in table.Rows)
                for (var c = 1; c < table.Cells.Count; c++)
                    _model.AddConstr(X(first, row[0]) <= X(table.Cells[c], row[c]), "");
        }
    }

    private GRBVar X(Cell cell, int k)
    {
        return _x[cell.Week][cell.Player, k];
    }

    private Match Decode()
    {
        int[][] weeks =
        [
            .. _x.Select(week => Enumerable.Range(0, _layout.Players)
                .Select(i => Enumerable.Range(0, _layout.Groups).First(k => week[i, k].X > 0.5))
                .ToArray())
        ];

        return Schedule.ToMatch(Schedule.Rounds(_layout, weeks));
    }
}
