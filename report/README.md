# Report

Assignment 2 report on the SAT, CP and ILP solvers of this repository, written as an article in the Elsevier `cas-sc`
template.

| Path | Content |
|---|---|
| `main.tex`, `preamble.tex` | The report source |
| `main.pdf` | The compiled report |
| `slides.tex`, `slides.pdf` | Vietnamese presentation: 18 main slides and 2 backup slides; blue title banners, editable LaTeX source |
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

Rebuild the slides from this directory with `nice -n 10 tectonic slides.tex` (or XeLaTeX).
The deck uses Arial when available and falls back to TeX Gyre Heros. Verify the rendered PDF after changing fonts.
Slides cite report sections and repository data; the A/B table is separate from the 20-instance benchmark.
