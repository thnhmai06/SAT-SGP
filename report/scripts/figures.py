"""Draws the figures of the report from data/final-results.csv and data/model-size.csv with cnsplots."""
from pathlib import Path

import cnsplots as cp
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd

root = Path(__file__).resolve().parent.parent
out = root / "figures"
runs = pd.read_csv(root / "data" / "final-results.csv")
size = pd.read_csv(root / "data" / "model-size.csv")
LIMIT = 1800
SOLVERS = ["sat", "cp", "ilp"]
LABEL = {"sat": "SAT (Kissat)", "cp": "CP (CP Optimizer)", "ilp": "ILP (Gurobi)"}
COLOR = {"sat": cp.BLUE, "cp": cp.ORANGE, "ilp": cp.GREEN}


def key(name):
    return tuple(int(x) for x in name.split("-"))


order = sorted(runs.instance.unique(), key=lambda s: (key(s)[0] * key(s)[1], key(s)))
runs["answered"] = runs.status.isin(["SAT", "UNSAT"])
runs["time"] = np.where(runs.answered, runs.total_s.astype(float), np.nan)
runs["Solver"] = runs.solver.map(LABEL)

# Figure 1: CPU time per instance, log scale, timeouts drawn at the limit with hatching.
fig = cp.figure(520, 220)
ax = fig.add_subplot(111)
width = 0.27
x = np.arange(len(order))
for s_i, s in enumerate(SOLVERS):
    sub = runs[runs.solver == s].set_index("instance").reindex(order)
    t = sub.time.fillna(LIMIT).clip(lower=0.01).values
    bars = ax.bar(x + (s_i - 1) * width, t, width, color=COLOR[s], label=LABEL[s], edgecolor="white", linewidth=0.3)
    for b, ok in zip(bars, sub.answered.values):
        if not ok:
            b.set_facecolor("white")
            b.set_edgecolor(COLOR[s])
            b.set_hatch("////")
ax.axhline(LIMIT, color=cp.GRAY, linestyle="--", linewidth=0.8)
ax.text(len(order) - 0.5, LIMIT * 1.15, "time limit 1800 s", ha="right", va="bottom", fontsize=6, color=cp.GRAY)
ax.set_yscale("log")
ax.set_ylim(0.01, 6000)
ax.set_xticks(x)
ax.set_xticklabels(order, rotation=60, ha="right", fontsize=6)
ax.set_xlabel("Instance g-p-w (ordered by number of players)")
ax.set_ylabel("CPU time (s)")
ax.legend(loc="upper left", ncols=3, frameon=False)
cp.setup_ax(ax)
ax.set_xticks(x)
ax.set_xticklabels(order, rotation=60, ha="right", rotation_mode="anchor", fontsize=6)
cp.savefig(out / "time-per-instance.pdf", fig=fig)
plt.close(fig)

# Figure 2: cactus plot, instances answered within a CPU budget.
rows = []
for s in SOLVERS:
    times = np.sort(runs[(runs.solver == s) & runs.answered].time.values)
    for i, t in enumerate(times, 1):
        rows.append({"Solver": LABEL[s], "CPU time (s)": t, "Instances answered": i})
cactus = pd.DataFrame(rows)
fig = cp.figure(250, 190)
ax = fig.add_subplot(111)
for s in SOLVERS:
    d = cactus[cactus.Solver == LABEL[s]]
    ax.step(np.r_[0.01, d["CPU time (s)"].values, LIMIT], np.r_[0, d["Instances answered"].values,
            d["Instances answered"].values[-1]], where="post", color=COLOR[s], label=LABEL[s], linewidth=1.2)
    ax.scatter(d["CPU time (s)"], d["Instances answered"], s=6, color=COLOR[s])
ax.set_xscale("log")
ax.set_xlim(0.01, LIMIT * 1.3)
ax.set_ylim(0, 20.5)
ax.axvline(LIMIT, color=cp.GRAY, linestyle="--", linewidth=0.8)
ax.set_xlabel("CPU time budget (s)")
ax.set_ylabel("Instances answered (of 20)")
ax.legend(loc="upper left", frameon=False)
cp.setup_ax(ax)
cp.savefig(out / "cactus.pdf", fig=fig)
plt.close(fig)

# Figure 3: model size against solving time: CNF clauses for SAT, constraints for CP, AND constraints for ILP.
size = size.copy()
size.loc[size.instance == "11-11-12", ["sat_vars", "sat_clauses"]] = [169037, 27518825]
merged = runs.merge(size, on="instance")
fig = cp.figure(520, 175)
THRESHOLD = {"sat": 2e6, "cp": 5e3, "ilp": 5e4}
for idx, (s, col, xl) in enumerate([("sat", "sat_clauses", "CNF clauses"),
                                    ("cp", "cp_constraints", "CP constraints"),
                                    ("ilp", "ilp_and", "AND constraints (z variables)")]):
    ax = fig.add_subplot(1, 3, idx + 1)
    d = merged[(merged.solver == s)].dropna(subset=[col])
    ok = d[d.answered]
    to = d[~d.answered]
    ax.scatter(ok[col], ok.time, s=14, color=COLOR[s], label="answered")
    ax.scatter(to[col], [LIMIT] * len(to), s=18, marker="x", color=cp.RED, label="timeout (1800 s)")
    for _, r in ok.iterrows():
        if r[col] > THRESHOLD[s] or r.time > 100:
            right = r[col] >= d[col].nlargest(2).min()
            ax.annotate(r.instance, (r[col], r.time), fontsize=5, xytext=(-4 if right else 4, -8),
                        ha="right" if right else "left", textcoords="offset points")
    ax.set_xscale("log")
    ax.set_yscale("log")
    ax.set_xlabel(xl)
    ax.set_ylabel("CPU time (s)")
    ax.set_title(f"({'abc'[idx]}) {LABEL[s]}", fontsize=8)
    ax.set_ylim(0.01, 8000)
    ax.legend(loc="upper left", frameon=False)
    cp.setup_ax(ax)
cp.savefig(out / "size-vs-time.pdf", fig=fig)
plt.close(fig)

# Figure 4: peak memory of every run.
fig = cp.figure(250, 190)
ax = fig.add_subplot(111)
mem = runs.copy()
mem["Peak RSS (MB)"] = mem.peak_rss_mb
cp.stripplot(mem, x="Solver", y="Peak RSS (MB)", order=[LABEL[s] for s in SOLVERS], size=3, ax=ax,
             palette=[COLOR[s] for s in SOLVERS], hue="Solver", hue_order=[LABEL[s] for s in SOLVERS])
ax.set_yscale("log")
ax.set_xlabel("")
if ax.get_legend():
    ax.get_legend().remove()
cp.setup_ax(ax)
cp.savefig(out / "memory.pdf", fig=fig)
plt.close(fig)
print("ok")
