"""Counts the size of the three models the solvers build, mirroring src/Solvers (Layout, SatEncoder, Counter,
CpoWriter, NseModel). Prime p-p-(p+1) instances (Liu's GS2 pattern) are not mirrored; their SAT size comes from the
run log."""
import sys
from itertools import combinations


def layout(g, p, w):
    n = g * p
    fixed = [[None] * n for _ in range(w)]
    for l in range(w):
        for i in range(n):
            fixed[l][i] = i // p if l == 0 else (i if i < min(g, p) else None)
    different = []

    def apart(week, group_of):
        groups = {}
        for i in range(n):
            groups.setdefault(group_of(i), []).append(i)
        for l in range(week + 1, w):
            for members in groups.values():
                different.append([(l, i) for i in members])

    apart(0, lambda i: i // p)
    complete = g == p and w == p + 1
    if complete:
        s = p
        for j in range(s, n):
            fixed[1][j] = j % s
            different.append([(l, j) for l in range(1, w)])
        apart(1, lambda i: i % s)
        if s in (8, 9):
            raise ValueError("conjectural family not mirrored")
        if s >= 11 and all(s % d for d in range(2, int(s ** .5) + 1)):
            # Liu's prime pattern: one table per later week and later block, each with s - 1 rows of s cells. The
            # values of the fixed GS_2 square are not mirrored, so only the CP and ILP sizes are valid here.
            tables = [(s - 1, s)] * ((w - 2) * (s - 2))
            return n, fixed, different, tables, True
    return n, fixed, different, [], False


def sat_size(g, p, w):
    n, fixed, different, _, prime = layout(g, p, w)
    if prime:
        raise ValueError("SAT size of the prime pattern is not mirrored")
    variables = n * g * w
    clauses = w * n * (1 + g * (g - 1) // 2)  # (1)
    if g > 1:
        per = sum(min(i, p) for i in range(1, n))
        c = (n - 1) + p
        for i in range(2, n):
            c += 2 * min(i - 1, p) + 2 * max(0, min(i, p) - 1)
        c += 1 + (1 if p > 1 else 0) + (n - p)
        variables += (w - 1) * g * per
        clauses += (w - 1) * g * c
    pair = 0
    for l in range(w):
        for m in range(l + 1, w):
            for k in range(g):
                for q in range(g):
                    ok = [fixed[l][i] in (None, k) and fixed[m][i] in (None, q) for i in range(n)]
                    cnt = sum(ok)
                    pair += cnt * (cnt - 1) // 2
    clauses += pair
    clauses += sum(1 for l in range(w) for i in range(n) if fixed[l][i] is not None)
    clauses += sum(len(c) * (len(c) - 1) // 2 * g for c in different)
    return variables, clauses, pair


def cp_size(g, p, w):
    n, fixed, different, tables, _ = layout(g, p, w)
    return n * w, w + (n * (n - 1) // 2 if w >= 2 else 0) + len(different) + len(tables)


def ilp_size(g, p, w):
    n, fixed, different, tables, _ = layout(g, p, w)
    pairs = n * (n - 1) // 2 if w >= 2 else 0
    binaries = n * g * w + pairs * w * g
    rows = w * (n + g) + pairs + len(different) * g + sum(1 + r * (c - 1) for r, c in tables)
    return binaries, rows, pairs * w * g


if __name__ == "__main__":
    print("instance,sat_vars,sat_clauses,sat_pair_clauses,cp_vars,cp_constraints,ilp_binaries,ilp_rows,ilp_and")
    for inst in sys.argv[1:]:
        g, p, w = map(int, inst.split("-"))
        try:
            sat = ",".join(map(str, sat_size(g, p, w)))
        except ValueError:
            sat = ",,"
        try:
            cv, cc = cp_size(g, p, w)
            ib, ir, ia = ilp_size(g, p, w)
            print(f"{inst},{sat},{cv},{cc},{ib},{ir},{ia}")
        except ValueError:
            print(f"{inst},{sat},,,,,")
