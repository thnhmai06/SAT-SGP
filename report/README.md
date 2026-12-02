# Report

Assignment 2 report on the SAT, CP and ILP solvers of this repository, written as an article in the Elsevier `cas-sc`
template.

| Path | Content |
|---|---|
| `main.tex`, `preamble.tex` | The report source |
| `main.pdf` | The compiled report |
| `data/final-results.csv` | Final result of each (instance, solver) pair of the 20-instance run, staged 300/900/1800 s |
| `data/model-size.csv` | Sizes of the SAT, CP and ILP models, from `scripts/model_size.py` |
| `scripts/model_size.py` | Counts model sizes by mirroring `src/Solvers` (checked against the sizes the program logs) |
| `scripts/tables.py` | Writes `tables/*.tex` from the CSV files |
| `scripts/figures.py` | Draws `figures/*.pdf` with cnsplots |

Rebuild:

```sh
python3 scripts/model_size.py $(cut -d, -f1 data/final-results.csv | tail -n +2 | sort -u) > data/model-size.csv
python3 scripts/tables.py
python3 scripts/figures.py   # needs: pip install cnsplots
latexmk -pdf main.tex        # needs TeX Live with els-cas-templates and vntex
```

Alternatively, compile the report from this directory with `nice -n 10 tectonic main.tex`.
Tectonic downloads missing template and font files on its first run.
