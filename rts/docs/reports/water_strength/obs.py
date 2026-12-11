# rts/docs/reports/water_strength/obs.py
# P-013 suspect (c): summarises the scratch flood observer's output (floodobs_Program.cs.txt, one JSON line per game) per cell: the share of
# the damage Water's mobile army dealt, and of the damage it took, while the Water unit stood on its own team's flood; the same before
# 450 s; Water's damage to flyers on and off the flood; the share of Water army unit-seconds spent on its own flood. Sums over games
# (shares are of the summed damage). Also prints Water's wins and how many games it checked against batch records given as
# <cell>=<balance.jsonl> (result and end tick). Part of rts/docs/reports/water_strength; reads files, writes nothing.
# Usage: python3 obs.py <observer jsonl> [<cell>=<balance.jsonl> ...]
import json
import statistics
import sys


def share(a, b):
    """a / (a + b) as text with three decimals, '-' when both are 0."""
    return "%.3f" % (a / (a + b)) if a + b else "-"


def main():
    rows = [json.loads(line) for line in open(sys.argv[1], encoding="utf-8") if line.startswith("{")]
    # Batch records per cell, by game index, for the reproduction check.
    refs = {}
    for arg in sys.argv[2:]:
        cell, path = arg.split("=", 1)
        refs[cell] = {r["game"]: r for r in map(json.loads, open(path, encoding="utf-8")) if "matchup" in r}
    print("| Cell | Games (equal to batch record) | Water wins | Damage dealt on own flood, share (before 450 s) | Damage taken on own flood, share (before 450 s) | Damage to flyers on / off flood | Army time on own flood, median share (before 450 s) |")
    print("| --- | --- | --- | --- | --- | --- | --- |")
    for cell in sorted({r["matchup"] for r in rows}):
        g = [r for r in rows if r["matchup"] == cell]
        ref = refs.get(cell, {})
        equal = sum(1 for r in g if r["game"] in ref and (ref[r["game"]]["result"], ref[r["game"]]["end_tick"]) == (r["result"], r["end_tick"]))
        wins = sum(1 for r in g if r["result"] == "slot%d" % r["water_slot"])
        s = lambda k: sum(r[k] for r in g)
        flood = [r["on_flood_share"] for r in g if r["on_flood_share"] is not None]
        flood450 = [r["on_flood_share450"] for r in g if r["on_flood_share450"] is not None]
        print("| %s | %d (%s) | %d | %s (%s) | %s (%s) | %.0f / %.0f | %.3f (%.3f) |" % (
            cell, len(g), "%d" % equal if ref else "not checked", wins,
            share(s("dealt_own"), s("dealt_dry")), share(s("dealt450_own"), s("dealt450_dry")),
            share(s("taken_own"), s("taken_dry")), share(s("taken450_own"), s("taken450_dry")),
            s("dealt_air_own"), s("dealt_air_dry"), statistics.median(flood), statistics.median(flood450)))


if __name__ == "__main__":
    main()
