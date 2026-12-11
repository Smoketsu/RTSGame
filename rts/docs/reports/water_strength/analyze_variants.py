# rts/docs/reports/water_strength/analyze_variants.py
# P-013 paired variant tables: for each variant and cell under <scratch>/games/<variant>/<cell>_<n>/balance.jsonl, Water's wins with a 95 %
# Wilson interval, paired flips against the control variant "ctl" on the same game indices (to Water / away from Water) with the exact
# two-sided sign test, median end tick, Water's and the opponent's median army supply at 300 s and 450 s, and Water's trained army per game.
# Also checks the control against any reference records given with --ref (same result, end tick and state hash per game).
# Part of rts/docs/reports/water_strength; reads records, writes nothing.
# Usage: python3 analyze_variants.py <scratch dir> [--ref <cell> <balance.jsonl>] ...
import glob
import json
import math
import os
import statistics
import sys

# Cells in report order; Water is the second-named faction in each.
CELLS = ["skai_vs_water", "fire_vs_water", "earth_vs_water"]
# Variants in report order (only those with records are printed).
# Extra rows: a variant counted against its own baseline as well as against ctl. cmbest's own control (counter-mix off for both seats,
# shipped Water mix) is cmoff.
BASELINE = {"cmbest": "cmoff"}
ORDER = ["ctl", "spout", "grasp", "shell", "even", "aa", "noreef", "best", "cmoff", "cmbest", "wcm", "ocm", "floodoff", "dry100"]


def wilson(k, n, z=1.959964):
    """95 % Wilson score interval for k successes in n trials, as percentages (low, high)."""
    if n == 0:
        return (0.0, 0.0)
    p = k / n
    d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return (100 * max(0.0, c - h), 100 * min(1.0, c + h))


def sign_p(a, b):
    """Exact two-sided sign test p for a successes against b failures (ties dropped)."""
    n = a + b
    if n == 0:
        return 1.0
    k = min(a, b)
    tail = sum(math.comb(n, i) for i in range(k + 1)) / 2 ** n
    return min(1.0, 2 * tail)


def load(path):
    """Game records of a balance.jsonl keyed by game index."""
    out = {}
    with open(path, encoding="utf-8") as handle:
        for line in handle:
            rec = json.loads(line)
            if "matchup" in rec:
                out[rec["game"]] = rec
    return out


def water_slot(rec):
    """Slot (0 or 1) that plays Water in a record."""
    return 0 if rec["slot0"] == "water" else 1


def med(values):
    """Median of non-None values, '-' when none."""
    kept = [v for v in values if v is not None]
    return "%g" % statistics.median(kept) if kept else "-"


def main():
    scratch = sys.argv[1]
    # Reference record files per cell for the reproduction check.
    refs = {}
    args = sys.argv[2:]
    while args:
        assert args[0] == "--ref"
        refs[args[1]] = args[2]
        args = args[3:]
    # Records per (variant, cell): {game: record}; several runs of one cell (24 then 72) merge by game index.
    runs = {}
    for path in sorted(glob.glob(os.path.join(scratch, "games", "*", "*", "balance.jsonl"))):
        variant = path.split(os.sep)[-3]
        cell = os.path.basename(os.path.dirname(path)).rsplit("_", 1)[0]
        runs.setdefault((variant, cell), {}).update(load(path))
    for cell, ref in refs.items():
        mine, theirs = runs.get(("ctl", cell), {}), load(ref)
        same = [g for g in mine if g in theirs and (mine[g]["result"], mine[g]["end_tick"], mine[g]["state_hash"]) == (theirs[g]["result"], theirs[g]["end_tick"], theirs[g]["state_hash"])]
        print("Reproduction check %s: %d of %d control games equal the reference in result, end tick and state hash" % (cell, len(same), len(mine)))
    print()
    print("| Variant | Cell | Games | Water wins (Wilson 95 %) | Flips to / away from Water vs baseline (sign p) | Median end tick | Water army 300 / 450 s | Opponent army 300 / 450 s | Water trained per game | Opponent trained per game |")
    print("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |")
    # (variant, baseline) rows: every variant against ctl, then each BASELINE pair.
    rows = [(v, "ctl") for v in ORDER] + list(BASELINE.items())
    for variant, base in rows:
        for cell in CELLS:
            recs = runs.get((variant, cell))
            if not recs:
                continue
            ctl = runs.get((base, cell), {})
            games = sorted(recs)
            wins = sum(1 for g in games if recs[g]["result"] == "slot%d" % water_slot(recs[g]))
            lo, hi = wilson(wins, len(games))
            to = away = 0
            for g in games:
                if g in ctl and variant != "ctl":
                    a = recs[g]["result"] == "slot%d" % water_slot(recs[g])
                    b = ctl[g]["result"] == "slot%d" % water_slot(ctl[g])
                    to += a and not b
                    away += b and not a
            flips = "-" if variant == "ctl" else "%d / %d (%.3g) vs %s" % (to, away, sign_p(to, away), base)
            ws = lambda g: recs[g]["summary%d" % water_slot(recs[g])]
            os_ = lambda g: recs[g]["summary%d" % (1 - water_slot(recs[g]))]
            army = lambda s, i: s["army_supply"][i] if len(s.get("army_supply") or []) > i else None
            trained = {}
            for g in games:
                for u, n in ws(g).get("trained", {}).items():
                    if u != "water.tender":
                        trained[u] = trained.get(u, 0) + n
            mix = ", ".join("%s %.1f" % (u.split(".")[1], n / len(games)) for u, n in sorted(trained.items(), key=lambda x: -x[1]))
            # The opponent's trained army per game, its worker (Fledgling, Stoker, Quarrier) left out.
            other = {}
            for g in games:
                for u, n in os_(g).get("trained", {}).items():
                    if u not in ("skai.fledgling", "fire.stoker", "earth.quarrier"):
                        other[u] = other.get(u, 0) + n
            omix = ", ".join("%s %.1f" % (u.split(".")[1], n / len(games)) for u, n in sorted(other.items(), key=lambda x: -x[1]))
            print("| %s | %s | %d | %d (%.1f to %.1f) | %s | %s | %s / %s | %s / %s | %s | %s |" % (
                variant, cell, len(games), wins, lo, hi, flips, med([recs[g]["end_tick"] for g in games]),
                med([army(ws(g), 1) for g in games]), med([army(ws(g), 2) for g in games]),
                med([army(os_(g), 1) for g in games]), med([army(os_(g), 2) for g in games]), mix, omix))


if __name__ == "__main__":
    main()
