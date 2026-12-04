# Review of the report

An earlier revision used the humanizer and research-paper-writing checklists. The latest revision checks the
external review against the source, CSV data, model-size script and repository documentation. No solver settings,
raw measurements or benchmark limits were changed, and no new benchmark runs were made.

## External review decisions (December 2026)

| Finding | Decision and evidence |
|---|---|
| Same model / paradigm-only comparison is overstated | Accepted: the formulations preserve the same schedule set but use different representations and implied constraints. One engine per paradigm confounds engine and paradigm effects; stated in the abstract, introduction and threats. |
| Aggregated constraints always improve CP and ILP | Accepted: CP sets have no demonstrated speed-up; the 7-7-8 improvement is from the tight-instance equality (5.90 to 2.00 s). ILP accepts the 5-3-6 regression in exchange for improvements on larger A/B cases. The non-tight 9-3-11 control is explicitly marked. |
| Weak LP relaxation proves the cause of ILP slowness | Accepted with a stronger qualification: x = 1/g, z = 0 illustrates only local AND rows for two unfixed variables, not feasibility of the full relaxation. No LP solutions or search-node statistics were measured. The model has no objective. |
| CP does not learn from failures | Removed the blanket claim and the causal explanation for 6-5-5. The review's specific failure-directed-search justification does not establish use here: IBM limits that feature to models with interval variables, whereas CpoWriter uses integer variables. |
| Memory is SAT's first limiting resource | Removed: storage grows, but no present run reaches a memory limit. The 13-13-14 memory figure belongs to an earlier run. |
| ILP gap is at most three orders of magnitude | Corrected: unrounded CSV ratios on the four named cases range from 675.19 to 5516.13, approximately 2.8 to 3.7 orders. The review's 664 uses rounded table entries. |
| CPU/wall difference below 1% | Removed entirely. The proposed qualification to runs longer than 1 s is also false: CP 6-3-8 records 272.503 s CPU versus 266.729 s wall. |
| Numerical and protocol inconsistencies | Corrected the reversed 6-3-8 / 6-5-5 times and the current 7-7-8 clause total (736715). Removed obsolete pruning totals; clarified from-scratch staged retries, practical ties and the slow short-week ILP cases. |
| Cross-paper speed-up claims | Replaced with descriptive comparisons and explicit hardware, time-measure, version and configuration differences. The subset's selection rule is not recorded; no representative sampling claim is made. |
| Ambiguous equations, C8 and instance names | Added P1/P2 tags and defined g-p-w; clarified that C8 makes each player's weeks 2..w groups pairwise distinct. Unverified misprint accusations are replaced by a pointer to the repository's documented indexing choices. |
| Presentation and references | Removed the unreadable terminal screenshot, moved the internal specification audit to Appendix B, shortened acknowledgements, replaced tool-name keywords, added author initials and the verified DOI, and removed the ineffective bibliography-style command. Writing checklists remain in the source declaration rather than the scientific bibliography. |
| Wider related work and new experiments | Deferred: a broader literature survey is optional for this correction pass. CPLEX MIP, CP-SAT, repeat trials, LP diagnostics and full-benchmark runs require separate work; no results are invented. |

External checks: [IBM FailureDirectedSearch documentation](https://www.ibm.com/docs/en/icos/22.1.1?topic=fields-failuredirectedsearch-field),
[Gurobi's description of conflict analysis](https://www.gurobi.com/wp-content/uploads/2022-10-Paris_Advanced_Algorithms.pdf#page=58),
and [publisher DOI metadata via Crossref](https://api.crossref.org/works/10.1051/ro/2025155).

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
| Paper writing, tables | Vertical rules, mixed precision, no units or direction | Vertical rules replaced by `\cmidrule`; present-run table times use two decimals, historical/published source precision is retained; units, direction and PAR-2 definition are stated |
| Humanizer §19 | Bold labels on paragraphs ("Counting bound.", "Protocol.", "Why CP is fastest.") and on list items | Labels removed; Discussion uses subsections |
| Humanizer §1 | "the model, rather than the paradigm, is held fixed"; "grows with the hardness rather than with the size" | Stated directly |
| Humanizer §25, §5 | "we list them as future work rather than report numbers we did not measure"; "there is no before/after merge difference to measure" | Removed or rephrased as a fact |
| Humanizer §13 | "provably equal", "the most robust overall" | Replaced by the measured facts |

Dashes that remain are part of names (CRediT roles, journal and conference titles) or number ranges.

## Claim-evidence map

| Claim | Evidence | Status |
|---|---|---|
| SAT answers 18, CP 17, ILP 14 of 20 under the staged 300/900/1800 s wall-clock protocol | `data/final-results.csv`, table `tab:results` | supported; retained times exclude earlier timed-out attempts |
| Every reported schedule passes the validator; no two solvers disagree | No `INVALID_*` status in the results | supported |
| CP records the minimum CPU time on 13 instances | `data/final-results.csv`, table `tab:results` | supported as an observation; sub-0.1 s gaps are not meaningful wins |
| SAT answers every instance CP answers, plus `6-5-5` | Table `tab:results` | supported |
| ILP/CP ratios on 8-4-7, 9-4-8, 10-9-3 and 19-10-2 range from about 675 to 5516 | Unrounded `total_s` in `data/final-results.csv` | supported; descriptive single-run ratios |
| Local AND rows allow fractional membership without a positive meeting variable | x_i = x_j = 1/g, z = 0 satisfies the local linearisation for g >= 2 | algebraic illustration only; not a full LP witness or measured cause of runtime |
| The three formulations accept the same schedules | Shared `Layout`; native constraints express NSE or implied consequences | supported by construction; constraint representations differ |
| Tight equality helps CP on 7-7-8; aggregated sets have mixed effects | Table `tab:ab` (A/B, 120 s) | CP sets alone show no benefit; ILP has both gains and a regression |
| Clause (10) is 63 to 97 % of the CNF for the listed w >= 5 cases with a known share | Table `tab:size`, `scripts/model_size.py` | supported; the 11-11-12 share is not available |
| Present SAT and published SAT times differ on 7-7-8 | 43.32 s versus 4.4 s | descriptive only; hardware and configurations differ |

## Self-review

| Dimension | Question | Status |
|---|---|---|
| Contribution | Does the report give new knowledge? | Course report comparing three configured, equivalent formulations on a shared layout; no isolated paradigm effect claimed. |
| Writing clarity | Can a reader rebuild the models? | Pass: clauses, CP and ILP constraints, code listings and the repository |
| Writing clarity | Stable terms? | Pass: "tight", "layout", "different sets", "aggregated constraints" used with one meaning |
| Experimental strength | Are differences large enough? | Large gaps on several hard instances; differences below 0.1 s are treated as practical ties, with no measured variance estimate |
| Evaluation completeness | Ablation for each design choice? | Partial: aggregated constraints have an A/B table; pruning of clause (10) and symmetry breaking have no ablation in this run |
| Evaluation completeness | All baselines the assignment names? | Needs new experiment: CPLEX MIP and CP-SAT are listed as future work |
| Evaluation completeness | Repetitions? | Needs new experiment: one retained measurement per pair, staged retries, no repeated trials at a common limit |
| Method soundness | Hidden assumptions? | Pass: conjectural constraints are marked and never yield Unsatisfied |

## Verification of this revision

- Checked all 60 CSV rows and the generated result table: answer counts 18/17/14 and PAR-2 values
  451.61/554.44/1250.44 s agree. The present-run columns in the historical table also agree with the CSV.
- Recomputed the current 7-7-8 SAT size and checked equation, listing and bibliography references.
- Compiled with Tectonic 0.17.0 at low priority and rendered all 14 pages for visual inspection. Vietnamese names
  use explicit T5 accent commands, which also work with XeTeX. The source and work-assignment tables fit the text
  width; the memory figure stays by its explanation; the two appendices start on separate pages.
- No missing-character or unresolved-reference warnings remain. The class still emits an internal overfull-box
  warning at `maketitle`; the rendered first page was inspected and has no visible clipping or overlap.
- Raw CSV files, solver code and benchmark settings were unchanged. The optional wider literature survey and
  additional experiments remain future work.

## Slide revision (4 December 2026)

- Replaced the stale PDF with 18 main slides and two backup slides, using a white background, black text,
  large type and short tables. Added editable `slides.tex` and its rebuild command to the README.
- Covered the implemented techniques: ALO and pairwise AMO, NSC, SB1/SB2, C8/C9, Liu family restrictions and
  GS2 backtracking, fixed-cell pruning, CP globals and tight equality, ILP AND/clique/table constraints,
  independent validation, process measurement and analysis scripts. Unimplemented extensions remain future work.
- Aligned claims with the reviewed report: equivalent solution sets do not isolate paradigm effects;
  CP sets alone show no measured gain; the tight equality helps 7-7-8; ILP clique effects are mixed;
  weak local AND relaxation is a hypothesis, and no observed memory limit was claimed.
- Checked the aggregate results and selected-case times against the CSV, and verified the 3-3-4 example
  has 36 distinct pairs. Built and visually inspected all 20 slides; checked page bounds, one-line titles,
  numbering and the absence of overfull boxes or missing glyphs. Sources are given on each slide.
- Updated the report's presentation description and AI declaration, rebuilt its 14-page PDF, and inspected
  the three changed pages. Solver code, raw data and benchmark settings were unchanged.

### Vietnamese slide revision

- Translated the 20-slide deck into Vietnamese at the authors' request, preserving technical names,
  formulas, reference titles and measured values. Added solid blue title banners with white headings;
  body text remains black on white. Shortened copy to keep every heading on one line.
- Recompiled and inspected all pages for Vietnamese glyphs, table fit and clipping. Verified 20 pages,
  blue banners, white single-line headings, page bounds, numbering and agreement with the result CSV.
  The slide build has no overfull-box, missing-character or unresolved-reference warnings.
