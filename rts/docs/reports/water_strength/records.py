# rts/docs/reports/water_strength/records.py
# P-013 suspect (b), economy and tempo, from committed --balance records only: per faction and cell (re-measure of P-009 and P-011, base
# seed 7701042219, 10 cells, plus any extra balance.jsonl given) the medians of income per 60 s, workers, producers, army supply and
# non-worker spending at 180 / 300 / 450 s, first depot and first army unit, workers lost, the trained mix per game and its army value per
# supply. Prints Markdown tables. Part of rts/docs/reports/water_strength; reads records, writes nothing.
# Usage: python3 records.py <remeasure_p009_p011 folder> [extra balance.jsonl ...]
import glob
import json
import os
import statistics
import sys

# Armed unit costs and supply, read once from rts/data/units (common, rare, supply) by unit ID.
UNITS = {}


def load_units(root):
    """Fills UNITS from every unit file under <root>/rts/data/units (comment lines stripped)."""
    import re
    for path in glob.glob(os.path.join(root, "rts", "data", "units", "*", "*.json")):
        with open(path, encoding="utf-8") as handle:
            data = json.loads(re.sub(r"^\s*//.*$", "", handle.read(), flags=re.M))
        UNITS[data["id"]] = (data["cost_common"], data["cost_rare"], data["supply"], "weapon" in data and not data.get("can_gather") and data.get("kind", "unit") == "unit")


def med(values):
    """Median of the non-None values, or None. Unit: as the values."""
    kept = [v for v in values if v is not None]
    return statistics.median(kept) if kept else None


def at(seq, index):
    """seq[index] or None when the list is too short."""
    return seq[index] if seq is not None and len(seq) > index else None


def cum(buckets, upto):
    """Sum of common plus rare in the first upto buckets of [[common, rare], ...]; None when the game ended earlier. Unit: resource units."""
    if len(buckets) < upto:
        return None
    return sum(c + r for c, r in buckets[:upto])


def slot_rows(path):
    """Yields (faction, opponent, won, summary, record) for both slots of every game record in a balance.jsonl."""
    with open(path, encoding="utf-8") as handle:
        for line in handle:
            rec = json.loads(line)
            if "matchup" not in rec:
                continue
            for slot in (0, 1):
                yield rec["slot%d" % slot], rec["slot%d" % (1 - slot)], rec["result"] == "slot%d" % slot, rec["summary%d" % slot], rec


def main():
    # The re-measure folder and any extra record files.
    folder, extra = sys.argv[1], sys.argv[2:]
    load_units(os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "..")))
    # Record files to read, re-measure cells first.
    files = sorted(glob.glob(os.path.join(folder, "*", "balance.jsonl"))) + extra
    # Rows per (faction, opponent): list of (won, summary, record).
    rows = {}
    for path in files:
        for fac, opp, won, s, rec in slot_rows(path):
            if fac == opp:
                opp = opp + " (mirror)"
            rows.setdefault((fac, opp, os.path.basename(os.path.dirname(path)) if path in extra else "remeasure"), []).append((won, s, rec))
    print("| Faction against | Source | Slot-games | Wins | Income/60 s 180 / 300 / 450 | Workers 180 / 300 / 450 | Producers 180 / 300 / 450 | Army supply 180 / 300 / 450 | Non-worker spend by 180 / 300 / 450 | First depot s | First army unit s | Workers lost (pre-overrun) |")
    print("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |")
    for key in sorted(rows):
        fac, opp, src = key
        data = rows[key]
        summ = [s for _, s, _ in data]
        f3 = lambda fn: " / ".join("%g" % m if m is not None else "-" for m in (med([fn(s, i) for s in summ]) for i in range(3)))
        inc = f3(lambda s, i: at(s.get("income_60"), i))
        wk = f3(lambda s, i: at(s.get("workers_by_bucket"), (5, 9, 14)[i]))
        prod = f3(lambda s, i: at(s.get("producers"), i))
        army = f3(lambda s, i: at(s.get("army_supply"), i))
        spend = f3(lambda s, i: cum(s.get("spent_other_by_bucket", []), (6, 10, 15)[i]))
        depot = med([(s["drop_off_ticks"][0] / 20.0) if s.get("drop_off_ticks") else None for s in summ])
        armed = [min([t for u, t in s.get("first_tick", {}).items() if UNITS.get(u, (0, 0, 0, False))[3]] or [None]) for s in summ]
        first = med([t / 20.0 if t is not None else None for t in armed])
        lost = med([s.get("worker_losses") for s in summ])
        pre = med([s.get("worker_losses_pre_overrun") for s in summ])
        print("| %s vs %s | %s | %d | %d | %s | %s | %s | %s | %s | %s | %s | %s (%s) |" % (fac, opp, src, len(data), sum(w for w, _, _ in data), inc, wk, prod, army, spend,
              "%g" % depot if depot is not None else "-", "%g" % first if first is not None else "-", lost, pre))
    print()
    print("Trained army per slot-game (mean), army value trained per game and value per supply (common + rare):")
    print()
    print("| Faction against | Source | Trained per game | Army value per game | Value per supply |")
    print("| --- | --- | --- | --- | --- |")
    for key in sorted(rows):
        fac, opp, src = key
        data = rows[key]
        tot = {}
        for _, s, _ in data:
            for u, n in s.get("trained", {}).items():
                if UNITS.get(u, (0, 0, 0, False))[3]:
                    tot[u] = tot.get(u, 0) + n
        n = len(data)
        value = sum((UNITS[u][0] + UNITS[u][1]) * c for u, c in tot.items()) / n
        supply = sum(UNITS[u][2] * c for u, c in tot.items()) / n
        mix = ", ".join("%s %.1f" % (u.split(".")[1], c / n) for u, c in sorted(tot.items(), key=lambda x: -x[1]))
        print("| %s vs %s | %s | %s | %.0f | %.1f |" % (fac, opp, src, mix, value, value / supply if supply else 0))


if __name__ == "__main__":
    main()
