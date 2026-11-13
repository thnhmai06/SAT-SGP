using Gurobi;
using SGP.Domain;
using SGP.Solvers.Common;
using SGP.Solvers.Contracts;

namespace SGP.Solvers.Ilp;

/// <summary>
///     The pair model: <c>y[week][i, j]</c> is 1 when two players share a group. Players who met in week 0 have no
///     variable, so the pair counts as never together. Repeated meetings are allowed and minimized, so a solution of cost
///     0
///     is a valid schedule.
/// </summary>
internal sealed class PairModel : ISolverModel
{
    /// <summary>The default number of transitivity constraints up to which all of them are added before solving.</summary>
    internal const int DefaultEagerLimit = 200_000;

    private readonly GRBEnv _env;
    private readonly Layout _layout;
    private readonly GRBModel _model;
    private readonly GRBVar?[][,] _together;

    /// <param name="instance">The instance to solve.</param>
    /// <param name="threads">The number of threads Gurobi may use.</param>
    /// <param name="eagerLimit">Up to this many transitivity constraints are added before solving; beyond it they are lazy.</param>
    /// <param name="orderWeeks">Whether to order the weeks (symmetry rule 5), or <see langword="null" /> to follow the layout.</param>
    public PairModel(Instance instance, int threads, int eagerLimit = DefaultEagerLimit, bool? orderWeeks = null)
    {
        _layout = new Layout(instance);
        _env = new GRBEnv(true);
        _env.Set(GRB.IntParam.OutputFlag, 0);
        _env.Start();
        _model = new GRBModel(_env);
        _model.Parameters.Threads = threads;
        // TEMPORARY, for measuring: ILP_TUNE="Name=value,..." sets Gurobi parameters (any name Gurobi knows, such as
        // MIPFocus, Symmetry, Cuts, Presolve, Heuristics) or the model switches Rule5=0|1 and Eager=<limit>.
        if (Environment.GetEnvironmentVariable("ILP_TUNE") is { Length: > 0 } tune)
            foreach (var pair in tune.Split(',').Select(item => item.Split('=')))
                switch (pair[0])
                {
                    case "Rule5":
                        orderWeeks = pair[1] == "1";
                        break;
                    case "Eager":
                        eagerLimit = int.Parse(pair[1]);
                        break;
                    default:
                        _model.Set(pair[0], pair[1]);
                        break;
                }

        var players = _layout.Players;
        _together = new GRBVar?[_layout.Weeks][,];

        for (var week = 1; week < _layout.Weeks; week++)
        {
            var grid = _together[week] = new GRBVar?[players, players];

            for (var i = 0; i < players; i++)
            for (var j = i + 1; j < players; j++)
                if (!_layout.MetInFirstWeek(i, j))
                    grid[i, j] = grid[j, i] = _model.AddVar(0, 1, 0, GRB.BINARY, "");
        }

        _model.Update();
        AddDegrees();
        AddMeetings();
        FixAnchors();

        if (orderWeeks ?? _layout.OrderWeeks)
            OrderWeeks();

        var triples = 3L * players * (players - 1) * (players - 2) / 6 * (_layout.Weeks - 1);

        if (triples <= eagerLimit)
        {
            AddAllTransitivity();
        }
        else
        {
            // Gurobi needs this set before a callback adds lazy constraints.
            _model.Parameters.LazyConstraints = 1;
            _model.SetCallback(new Lazy(this));
        }
    }

    public SolveOutcome Solve(TimeSpan timeLimit)
    {
        if (timeLimit != Timeout.InfiniteTimeSpan)
            _model.Parameters.TimeLimit = timeLimit.TotalSeconds;

        _model.Optimize();

        switch (_model.Status)
        {
            case GRB.Status.INFEASIBLE or GRB.Status.INF_OR_UNBD:
                return new SolveOutcome(SolveStatus.Unsatisfied);
            case GRB.Status.OPTIMAL:
                return _model.ObjVal < 0.5
                    ? new SolveOutcome(SolveStatus.Satisfied, Decode()!)
                    : WithBest(SolveStatus.Unsatisfied);
            default:
                return WithBest(SolveStatus.Unknown);
        }
    }

    public void Dispose()
    {
        _model.Dispose();
        _env.Dispose();
    }

    // The schedule with the fewest repeated meetings found so far, if any.
    private SolveOutcome WithBest(SolveStatus status)
    {
        return _model.SolCount > 0 && Decode() is { } match
            ? new SolveOutcome(status, match)
            : new SolveOutcome(status);
    }

    private void AddDegrees()
    {
        for (var week = 1; week < _layout.Weeks; week++)
        for (var i = 0; i < _layout.Players; i++)
        {
            var degree = new GRBLinExpr();

            for (var j = 0; j < _layout.Players; j++)
                if (_together[week][i, j] is { } y)
                    degree += y;

            _model.AddConstr(degree == _layout.GroupSize - 1, "");
        }
    }

    private void AddMeetings()
    {
        var later = _layout.Weeks - 1;

        for (var i = 0; i < _layout.Players; i++)
        for (var j = i + 1; j < _layout.Players; j++)
        {
            if (_layout.MetInFirstWeek(i, j))
                continue;

            var total = new GRBLinExpr();

            for (var week = 1; week < _layout.Weeks; week++)
                total += _together[week][i, j]!;

            // Spare 0 means every pair must meet, so a missing meeting is never a way out; otherwise only repeats cost.
            if (_layout.Spare == 0)
                _model.AddConstr(total >= 1, "");

            if (later < 2)
                continue;

            var extra = _model.AddVar(0, GRB.INFINITY, 1, GRB.INTEGER, "");
            _model.AddConstr(total <= 1 + extra, "");
        }
    }

    // The first group of week 1 holds player 0 and the first player of each other week-0 group.
    private void FixAnchors()
    {
        if (_layout.Weeks < 2 || _layout.GroupSize > _layout.Groups)
            return;

        var anchors = _layout.Anchors;

        for (var j = 1; j < _layout.Players; j++)
        {
            if (_together[1][0, j] is not { } y)
                continue;

            var inside = anchors.Contains(j) ? 1 : 0;
            y.LB = y.UB = inside;
        }

        for (var a = 1; a < anchors.Count; a++)
        for (var b = a + 1; b < anchors.Count; b++)
            _together[1][anchors[a], anchors[b]]!.LB = 1;
    }

    // Symmetry rule 5: the smallest mate of player 0 never decreases from one week to the next. Equal values are allowed,
    // so a schedule with repeated meetings is kept too.
    private void OrderWeeks()
    {
        var first = _layout.GroupSize;

        for (var week = 1; week < _layout.Weeks - 1; week++)
        for (var j = first; j < _layout.Players; j++)
        {
            var earlier = new GRBLinExpr();

            for (var mate = first; mate <= j; mate++)
                if (_together[week][0, mate] is { } y)
                    earlier += y;

            _model.AddConstr(_together[week + 1][0, j]! <= earlier, "");
        }
    }

    private void AddAllTransitivity()
    {
        for (var week = 1; week < _layout.Weeks; week++)
        for (var i = 0; i < _layout.Players; i++)
        for (var j = i + 1; j < _layout.Players; j++)
        for (var k = j + 1; k < _layout.Players; k++)
        {
            AddChain(week, i, j, k);
            AddChain(week, i, k, j);
            AddChain(week, j, i, k);
        }
    }

    // y[left, middle] + y[middle, right] - y[left, right] <= 1, with an absent pair counted as 0.
    private void AddChain(int week, int left, int middle, int right)
    {
        var grid = _together[week];

        if (grid[left, middle] is not { } first || grid[middle, right] is not { } second)
            return;

        var chain = first + second;

        if (grid[left, right] is { } closing)
            chain -= closing;

        _model.AddConstr(chain <= 1, "");
    }

    private Match? Decode()
    {
        var groupOf = new List<int[]> { _layout.FirstWeek() };

        for (var week = 1; week < _layout.Weeks; week++)
        {
            var values = new double[_layout.Players, _layout.Players];

            for (var i = 0; i < _layout.Players; i++)
            for (var j = i + 1; j < _layout.Players; j++)
                if (_together[week][i, j] is { } y)
                    values[i, j] = values[j, i] = y.X;

            var groups = Partition.Of(_layout.Players, _layout.GroupSize, (a, b) => values[a, b] > 0.5);

            if (groups is null)
                return null;

            groupOf.Add(groups);
        }

        return Schedule.ToMatch(Schedule.Rounds(_layout, groupOf));
    }

    private sealed class Lazy(PairModel owner) : GRBCallback
    {
        protected override void Callback()
        {
            if (where != GRB.Callback.MIPSOL)
                return;

            var layout = owner._layout;

            for (var week = 1; week < layout.Weeks; week++)
            {
                var values = new double[layout.Players, layout.Players];

                for (var i = 0; i < layout.Players; i++)
                for (var j = i + 1; j < layout.Players; j++)
                    if (owner._together[week][i, j] is { } y)
                        values[i, j] = values[j, i] = GetSolution(y);

                foreach (var (left, middle, right) in Transitivity.Broken(layout.Players, (a, b) => values[a, b] > 0.5))
                {
                    var grid = owner._together[week];
                    var chain = grid[left, middle]! + grid[middle, right]!;

                    if (grid[left, right] is { } closing)
                        chain -= closing;

                    AddLazy(chain, GRB.LESS_EQUAL, 1);
                }
            }
        }
    }
}