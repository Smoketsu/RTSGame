# rts/docs/reports/skirmish_cpu/timing_ab/analyze_fights.py: comparison B of the timing A/B. Joins the control and timing fights.jsonl on the fight ID and writes fights_compare.csv plus text tables (winner flips, change in value left, per unit type). Usage: python3 -I analyze_fights.py <control fights.jsonl> <timing fights.jsonl> <out csv> [candidate unit list file]
import sys, json, statistics, collections
ctl_path, tim_path, out_csv = sys.argv[1:4]
# The 18 units whose delay changed (definition IDs) and their new delay in ticks.
CHANGED = {"earth.guardian":4,"earth.lancer":5,"earth.sentinel":4,"earth.siege_beast":6,"fire.ember_slinger":5,"fire.magma_mortar":6,"fire.pyroclast":5,"fire.skyburner":5,
           "skai.roc_rider":5,"skai.stormcaller":4,"skai.talon_archer":5,"skai.thunderhead":5,"skai.windrunner":4,"water.ink_lobber":10,"water.leviathan":6,"water.reef_runner":4,
           "water.shellback":4,"water.spoutling":5}
def load(p):
    # fight id -> record
    return {r["fight"]: r for r in map(json.loads, open(p)) if "fight" in r}
c, t = load(ctl_path), load(tim_path)
assert set(c) == set(t), "fight sets differ"
def margin(r):
    # Signed value left of seat 0 minus seat 1 (fraction of start value). Range -1 to 1.
    return r["left0"] - r["left1"]
rows = []
for k in sorted(c):
    a, b = c[k], t[k]
    # Both mismatched-value fights are kept in the CSV but flagged and left out of the tables.
    rows.append((k, a["case"], a["army_value"], a["seat0"], a["seat1"], a["mismatch"], a["result"], b["result"], a["reason"], b["reason"], a["seconds"], b["seconds"], a["left0"], a["left1"], b["left0"], b["left1"]))
with open(out_csv, "w") as f:
    f.write("fight,case,army_value,seat0,seat1,mismatch,result_ctl,result_tim,reason_ctl,reason_tim,seconds_ctl,seconds_tim,left0_ctl,left1_ctl,left0_tim,left1_tim\n")
    for r in rows: f.write(",".join(str(x) for x in r) + "\n")
ok = [r for r in rows if not r[5]]
print("fights", len(rows), "value-matched", len(ok), "mismatched (left out of tables)", len(rows) - len(ok))
dec = lambda x: x in ("seat0", "seat1")
both = [r for r in ok if dec(r[6]) and dec(r[7])]
flips = [r for r in both if r[6] != r[7]]
print("decided in both arms", len(both), "winner flips", len(flips))
print("decided in control only", sum(1 for r in ok if dec(r[6]) and not dec(r[7])), "decided in timing only", sum(1 for r in ok if dec(r[7]) and not dec(r[6])))
print("result codes control", dict(collections.Counter(r[6] for r in ok)), "timing", dict(collections.Counter(r[7] for r in ok)))
d = [(r[14] - r[15]) - (r[12] - r[13]) for r in both]
print("median change in seat-0 margin (timing - control), decided in both:", round(statistics.median(d), 4), "mean", round(statistics.mean(d), 4))
# Winner's value left, change: positive = winner keeps more.
wl = [((r[14] if r[7] == "seat0" else r[15]) - (r[12] if r[6] == "seat0" else r[13])) for r in both if r[6] == r[7]]
print("median change in the (unchanged) winner's value left:", round(statistics.median(wl), 4), "over", len(wl))
chg = [r for r in both if any(u in CHANGED or any(m in CHANGED for m in ()) for u in (r[3], r[4]))]
dchg = [(r[14] - r[15]) - (r[12] - r[13]) for r in chg]
print("fights where a seat is one of the 18 changed single units:", len(chg), "median change in seat-0 margin", round(statistics.median(dchg), 4), "median |change|", round(statistics.median(abs(x) for x in dchg), 4))
print("median |change| in seat-0 margin, all decided in both:", round(statistics.median(abs(x) for x in d), 4), "; share of fights with any change in margin:", round(sum(1 for x in d if abs(x) > 1e-9) / len(d), 3))
sec = [r[11] - r[10] for r in both]
print("median change in duration (s):", round(statistics.median(sec), 2), "mean", round(statistics.mean(sec), 2))
print("\nflips by case:", dict(collections.Counter(r[1] for r in flips)))
print("flips involving a changed unit (either seat has one):", sum(1 for r in flips if any(u in CHANGED for u in (r[3], r[4]))), "of", len(flips))
print("\nFlipped fights:")
for r in flips: print("  ", r[0], r[6], "->", r[7], "margin", round(r[12]-r[13], 3), "->", round(r[14]-r[15], 3))
# Per unit: fights where the unit (single-unit side) appears, from its side: win rate, mean margin from its side, and the change.
print("\nPer unit and mix (sides that are a single unit or a named mix): decided fights, wins control -> timing, mean own-side margin control -> timing (change)")
side = collections.defaultdict(list)
for r in both:
    for seat, name in ((0, r[3]), (1, r[4])):
        sign = 1 if seat == 0 else -1
        win_c = (r[6] == "seat%d" % seat); win_t = (r[7] == "seat%d" % seat)
        side[name].append((win_c, win_t, sign * (r[12] - r[13]), sign * (r[14] - r[15])))
for name in sorted(side):
    v = side[name]; n = len(v)
    wc, wt = sum(x[0] for x in v), sum(x[1] for x in v)
    mc, mt = statistics.mean(x[2] for x in v), statistics.mean(x[3] for x in v)
    tag = ("changed %d" % CHANGED[name]) if name in CHANGED else ""
    print("  %-22s n=%3d wins %3d -> %3d  margin %+.3f -> %+.3f (%+.3f) %s" % (name, n, wc, wt, mc, mt, mt - mc, tag))
