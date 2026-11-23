"""Writes the LaTeX rows of the result and model-size tables from the CSV files in data/."""
from pathlib import Path

import pandas as pd

root = Path(__file__).resolve().parent.parent
runs = pd.read_csv(root / "data" / "final-results.csv")
size = pd.read_csv(root / "data" / "model-size.csv").set_index("instance")
STAGE = {"sample-300s": "300", "retry-900s": "900", "retry-1800s": "1800"}


def key(name):
    g, p, w = (int(x) for x in name.split("-"))
    return g * p, g, p, w


def fmt(t):
    return f"{t:.2f}" if t < 100 else f"{t:.1f}"


order = sorted(runs.instance.unique(), key=key)
lines = []
for inst in order:
    g, p, w = (int(x) for x in inst.split("-"))
    rows = runs[runs.instance == inst].set_index("solver")
    answered = rows[rows.status.isin(["SAT", "UNSAT"])]
    best = answered.total_s.idxmin() if len(answered) else None
    cells = []
    for s in ["sat", "cp", "ilp"]:
        r = rows.loc[s]
        if r.status in ("SAT", "UNSAT"):
            t = fmt(float(r.total_s))
            t = f"\\textbf{{{t}}}" if s == best else t
            cells.append(f"{r.status[0]} & {t} & {r.peak_rss_mb:.0f}")
        else:
            cells.append(f"TO & -- & {r.peak_rss_mb:.0f}")
    lines.append(f"\\inst{{{inst}}} & {g*p} & " + " & ".join(cells) + " \\\\")
(root / "tables").mkdir(exist_ok=True)
(root / "tables" / "results.tex").write_text("\n".join(lines) + "\n")

lines = []
for inst in order:
    r = size.loc[inst]
    g, p, w = (int(x) for x in inst.split("-"))
    if inst == "11-11-12":
        n = g * p
        pairs = n * (n - 1) // 2
        cp_vars = f"{n*w:,}".replace(",", "\\,")
        ilp_bin = f"{n*g*w + pairs*w*g:,}".replace(",", "\\,")
        lines.append(f"\\inst{{{inst}}} & 169\\,037 & 27\\,518\\,825$^{{\\dagger}}$ & -- & {cp_vars} & -- & {ilp_bin} & -- \\\\")
        continue
    v = [int(r[c]) for c in ["sat_vars", "sat_clauses", "sat_pair_clauses", "cp_vars", "cp_constraints",
                             "ilp_binaries", "ilp_rows"]]
    share = 100 * v[2] / v[1]
    lines.append(f"\\inst{{{inst}}} & {v[0]:,} & {v[1]:,} & {share:.0f}\\% & {v[3]:,} & {v[4]:,} & {v[5]:,} & {v[6]:,} \\\\"
                 .replace(",", "\\,"))
(root / "tables" / "size.tex").write_text("\n".join(lines) + "\n")
print(open(root / "tables" / "results.tex").read())
