# AGENTS.md

## Source of truth

The paper "An efficient SAT encoding for solving the Social Golfer Problem" (Kieu, Nguyen, To, RAIRO-OR 2026) is the
source of the model. The three solvers (`sat`, `cp`, `ilp`) express its NSE encoding: SAT clause by clause (leaving out
only clauses a fixed placement already satisfies, see `docs/solution.md` 2.4), CP and ILP in the native constructs of
their tool. Do not bring back ideas of the earlier models (meeting variables, extra symmetry-breaking rules, DRAT
checking, the ILP pair model or its penalty) unless the user asks.

CP and ILP may also state implied consequences of the NSE clauses in an aggregated native form (an `allDiff`, a clique
row, "exactly once" when every pair must meet), because they do not learn clauses as a SAT solver does. Such a
constraint keeps every schedule, and it stays only after an A/B run on the same instances and limit shows it faster;
`docs/solution.md` 3.4 records each one with its numbers.

Each solver has exactly one configuration, the fastest one to produce a schedule. Times are CPU time, as the paper
measures. Parts of the paper that only serve the
research comparison (baseline encodings, constraint-order sweeps, Glucose3, PBLib) are out of scope.

Constraints that are only conjectured to keep a schedule (Liu et al. C10 to C16 and the GS2 patterns) set
`Layout.Conjectural`, and a model with them never reports Unsatisfied. They apply only to the families Liu used them on
(p = 8, p = 9, prime p from 11); `docs/solution.md` appendix A holds their formulas and how the code reads them.

## Conventions

Code, identifiers, commits and documentation are in English, except the files under `docs`, which are in Vietnamese.
The paper counts players, groups and weeks from 1; the code counts from 0. `docs/solution.md` owns the model, and
`docs/running.md` and `docs/metric.md` own the commands and the measurements.

## Verify

```sh
dotnet build -c Release
dotnet test --solution SAT-SGP.slnx
```

Solver tests skip when their external tool is missing.
