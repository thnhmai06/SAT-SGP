# SAT-SGP

Solves the Social Golfer Problem with three solvers that share one problem model: a SAT solver (Kissat), a constraint
programming solver (IBM CP Optimizer) and an integer linear programming solver (Gurobi). The project compares what each
of them does best, so every instance is solved by the solver alone, without a precheck, a hand-built schedule or a local
search in front of it.

An instance `g-p-w` has `g` groups of `p` players, played for `w` weeks. A schedule is valid when every player is in
exactly one group each week and no two players share a group twice. The solver either returns a valid schedule or
concludes that none exists.

## Quick start

The program needs Linux and the .NET 10 SDK, plus the external tools of the solvers you want to
run. [Running the program](docs/running.md) lists them and how to install each one.

```sh
dotnet run -c Release --project src/SGP -- solve 4 3 5 --timeout 60
```

This solves 4-3-5 (12 players, 5 weeks) with all three solvers and prints a row of measurements for each.
`sgp capacity <out-dir>` sweeps a whole grid of instances and writes CSV reports.

## Solution

- [Solution design](docs/solution.md) explains the problem, the symmetry-breaking rules the three solvers share, the
  model of each solver, and the experiments behind every choice.
- [Running the program](docs/running.md) covers the external tools, the commands and the tests.
- [Metrics](docs/metric.md) lists every number the program measures and how it is computed.

## Layout

| Project                        | Role                                                                                                              |
|--------------------------------|-------------------------------------------------------------------------------------------------------------------|
| `src/Domain`                   | `Instance`, `Match`, `Round`, `Group` and `Player`, the vocabulary of the problem                                 |
| `src/Solvers/Contracts`        | `ISolver`, `ISolverModel` and the outcome of a solve                                                              |
| `src/Solvers/Common`           | What the three models share: the fixed first week, building a schedule from group numbers, running external tools |
| `src/Solvers/Sat`, `Cp`, `Ilp` | One project per solver                                                                                            |
| `src/Evaluation/Benchmark`     | Runs one solver in a child process, measures it and checks its schedule                                           |
| `src/Evaluation/Capacity`      | Sweeps a grid of instances and writes the reports                                                                 |
| `src/SGP`                      | The command line and the interactive form                                                                         |

Each project under `src` has a test project under `tests`.
