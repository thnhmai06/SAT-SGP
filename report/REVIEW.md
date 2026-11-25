# Review of the report

The report was edited against two guides: the humanizer skill (blader/humanizer), which removes patterns typical
of machine-written prose, and the research-paper-writing skill (Master-cai/Research-Paper-Writing-Skills), which
checks structure, claim-evidence alignment and table style. This file keeps the checks both guides ask for.

## Edits

| Guide | Finding | Edit |
|---|---|---|
| Paper writing, claim-evidence | `8-3-10` and `10-3-13` were called tight, but only `7-7-8` and `11-11-12` satisfy w(p-1) = n-1 | Instance list and the "Hard instances" section rewritten; `6-3-8` noted as the one instance at the counting bound |
| Paper writing, claim-evidence | `11-11-12` was said to be fast "thanks to Liu's fixed pattern", and four times faster than the paper "because of" it; no run isolates the pattern | Causal claims removed; the text states that the paper does not say which constraints it used |
| Paper writing, claim-evidence | The abstract called the limit "CPU time"; the limit is wall time, the measure is CPU time | Abstract and contribution list corrected |
| Paper writing, claim-evidence | "Kissat removes duplicates" was not checked | Replaced by "duplicate clauses do not change the set of models" |
| Paper writing, claim-evidence | ILP time on `6-6-7` (624 s) is wall time, next to a CPU time | Marked as wall time |
| Paper writing, claim-evidence | Liu et al. described as a set-based model; their model is an integer matrix in Choco | Corrected |
| Paper writing, introduction | No stated challenge: the introduction listed the three solvers without saying why one model matters | New paragraph: earlier studies change the model with the solver, so speed differences cannot be attributed to the paradigm |
| Paper writing, abstract | One long paragraph mixing method details and results | Rewritten as task, challenge, contribution, results |
| Paper writing, conclusion | No limitation | Limitation and next step added |
| Paper writing, tables | Vertical rules in three tables, mixed precision (1 and 2 decimals), no units or direction | Vertical rules replaced by `\cmidrule`; two decimals everywhere; "Time (s)", "Answered ↑", "PAR-2 (s) ↓"; PAR-2 definition in the caption |
| Humanizer §19 | Bold labels on paragraphs ("Counting bound.", "Protocol.", "Why CP is fastest.") and on list items | Labels removed; Discussion uses subsections |
| Humanizer §1 | "the model, rather than the paradigm, is held fixed"; "grows with the hardness rather than with the size" | Stated directly |
| Humanizer §25, §5 | "we list them as future work rather than report numbers we did not measure"; "there is no before/after merge difference to measure" | Removed or rephrased as a fact |
| Humanizer §13 | "provably equal", "the most robust overall" | Replaced by the measured facts |

Dashes that remain are part of names (CRediT roles, journal and conference titles) or number ranges.

## Claim-evidence map

| Claim | Evidence | Status |
|---|---|---|
| SAT answers 18, CP 17, ILP 14 of 20 within 1800 s | `data/final-results.csv`, Table 3 | supported |
| Every reported schedule passes the validator; no two solvers disagree | No `INVALID_*` status in the results | supported |
| CP is fastest on 13 instances | Table 3 | supported |
| SAT answers every instance CP answers, plus `6-5-5` | Table 3 | supported |
| ILP is up to three orders of magnitude slower on larger instances | `9-4-8`: 0.27 s against 1483.84 s; `19-10-2`: 0.18 s against 489.45 s | supported |
| The LP relaxation of the AND constraint carries almost no information | x = 1/g satisfies every row with z = 0 (argument, Section 8.3) | supported by argument, not by a measured LP bound |
| The three models accept the same schedules | Shared `Layout`; aggregated constraints are implied (Section 4.5) | supported by construction |
| Aggregated constraints speed up CP and ILP | Table 1 (A/B, 120 s) | supported; ILP is slower on `5-3-6` |
| Clause (10) is 63 to 97 % of the CNF when w ≥ 5 | Table 4 (`scripts/model_size.py`, checked against logged sizes) | supported |
| SAT is ten times slower than the paper on `7-7-8` | 43.32 s against 4.4 s | supported; cause not measured |

## Self-review

| Dimension | Question | Status |
|---|---|---|
| Contribution | Does the report give new knowledge? | Pass for a course report: a same-model comparison of three paradigms on one layout. Not new research. |
| Writing clarity | Can a reader rebuild the models? | Pass: clauses, CP and ILP constraints, code listings and the repository |
| Writing clarity | Stable terms? | Pass: "tight", "layout", "different sets", "aggregated constraints" used with one meaning |
| Experimental strength | Are differences large enough? | Pass on hard instances (orders of magnitude); differences below 0.1 s are within noise |
| Evaluation completeness | Ablation for each design choice? | Partial: aggregated constraints have an A/B table; pruning of clause (10) and symmetry breaking have no ablation in this run |
| Evaluation completeness | All baselines the assignment names? | Needs new experiment: CPLEX MIP and CP-SAT are listed as future work |
| Evaluation completeness | Repetitions? | Needs new experiment: one run per pair |
| Method soundness | Hidden assumptions? | Pass: conjectural constraints are marked and never yield Unsatisfied |
