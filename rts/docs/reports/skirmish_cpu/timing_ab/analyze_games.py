# rts/docs/reports/skirmish_cpu/timing_ab/analyze_games.py: comparisons A and E of the timing A/B. Reads, per arm, the --balance records (mixed and mirror cells) and the observer lines (timingobs), checks that the observer replay equals the record in every game, and writes games_<arm>.csv, pairings.csv, factions.csv, units.csv and the text tables. Usage: python3 -I analyze_games.py <scratch folder> <out folder>
import sys, json, glob, os, statistics, collections, math
S, OUT = sys.argv[1], sys.argv[2]
ARMS = ("control", "timing")
FACT = ("earth", "fire", "skai", "water")
TPS = 20  # ticks per second
def wilson(w, n, z=1.96):
    # Wilson interval of w successes in n trials, in percent.
    if n == 0: return (0.0, 0.0)
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d; h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return (100 * (c - h), 100 * (c + h))
def med(x):
    return statistics.median(x) if x else float("nan")
def load(arm):
    recs = []
    for part in ("mixed", "mirror"):
        for line in open(os.path.join(S, arm, "balance_" + part, "balance.jsonl")):
            r = json.loads(line)
            if "result" in r and "matchup" in r: recs.append(r)
    obs = {}
    for f in sorted(glob.glob(os.path.join(S, arm, "obs", "*.jsonl"))):
        for line in open(f):
            o = json.loads(line); obs[(o["matchup"], o["game"])] = o
    return recs, obs
data = {}
mismatch = []
for arm in ARMS:
    recs, obs = load(arm)
    for r in recs:
        o = obs.get((r["matchup"], r["game"]))
        if o is None: mismatch.append((arm, r["matchup"], r["game"], "no observer line")); continue
        if (o["result"], o["end_tick"], format(int(o["state_hash"]), "016x"), o["seed"]) != (r["result"], r["end_tick"], r["state_hash"], r["seed"]):
            mismatch.append((arm, r["matchup"], r["game"], "observer differs from record"))
    data[arm] = (recs, obs)
print("games per arm:", {a: len(data[a][0]) for a in ARMS}, "observer lines:", {a: len(data[a][1]) for a in ARMS})
print("observer-vs-record mismatches:", len(mismatch), mismatch[:5])
# digests
for a in ARMS: print("content digest", a, sorted({r["content_digest"] for r in data[a][0]}))
def winner(r):
    return {"slot0": r["slot0"], "slot1": r["slot1"]}.get(r["result"])
def pairing(r):
    return r["matchup"]
# ---- A: pairings
rows = []
print("\n## A. Per unordered pairing (mixed 24 games = 12 per ordered pairing; mirror 12 games)")
print("pairing | arm | games | wins by faction | draws | undecided | median length s")
for m in sorted({r["matchup"] for r in data["control"][0]}):
    a, b = m.split("_vs_")
    for arm in ARMS:
        g = [r for r in data[arm][0] if r["matchup"] == m]
        if a == b:
            dec = sum(1 for r in g if winner(r)); wins = {a: "n/a (mirror)"}
        else:
            wins = {a: sum(1 for r in g if winner(r) == a), b: sum(1 for r in g if winner(r) == b)}
        slot0 = sum(1 for r in g if r["result"] == "slot0"); slot1 = sum(1 for r in g if r["result"] == "slot1")
        draw = sum(1 for r in g if r["result"] == "draw"); und = sum(1 for r in g if r["result"] == "undecided")
        L = med([r["end_tick"] / TPS for r in g])
        print("%-18s %-8s %2d %s draws %d undecided %d median %.1f s (slot0 wins %d, slot1 wins %d)" % (m, arm, len(g), wins, draw, und, L, slot0, slot1))
        rows.append((m, arm, len(g), wins.get(a, ""), wins.get(b, "") if a != b else "", draw, und, round(L, 1), slot0, slot1))
open(os.path.join(OUT, "pairings.csv"), "w").write("pairing,arm,games,wins_first,wins_second,draws,undecided,median_seconds,slot0_wins,slot1_wins\n" + "\n".join(",".join(str(x) for x in r) for r in rows) + "\n")
# ---- A: per faction (cross-faction games only: a mirror game always has one win and one loss for the same faction)
print("\n## A. Per faction, all cross-faction games (wins / decided, Wilson 95%), and its seat-0 / seat-1 share")
frows = []
for arm in ARMS:
    for f in FACT:
        g = [r for r in data[arm][0] if f in r["matchup"].split("_vs_") and r["slot0"] != r["slot1"]]
        w = sum(1 for r in g if winner(r) == f); dec = sum(1 for r in g if winner(r))
        lo, hi = wilson(w, dec)
        L = med([r["end_tick"] / TPS for r in g])
        print("%-8s %-6s games %3d decided %3d wins %3d = %5.1f%% [%4.1f, %4.1f]  median length %.1f s" % (arm, f, len(g), dec, w, 100 * w / max(dec, 1), lo, hi, L))
        frows.append((arm, f, len(g), dec, w, round(100 * w / max(dec, 1), 1), round(lo, 1), round(hi, 1), round(L, 1)))
open(os.path.join(OUT, "factions.csv"), "w").write("arm,faction,cross_games,decided,wins,win_percent,wilson_low,wilson_high,median_seconds\n" + "\n".join(",".join(str(x) for x in r) for r in frows) + "\n")
allg = {a: data[a][0] for a in ARMS}
print("\nOverall: undecided", {a: sum(1 for r in allg[a] if r["result"] == "undecided") for a in ARMS}, "draws", {a: sum(1 for r in allg[a] if r["result"] == "draw") for a in ARMS},
      "median length s", {a: med([r["end_tick"] / TPS for r in allg[a]]) for a in ARMS})
same = sum(1 for r in allg["control"] for q in allg["timing"] if (q["matchup"], q["game"]) == (r["matchup"], r["game"]) and q["result"] == r["result"] and q["state_hash"] == r["state_hash"])
print("games with identical final hash in both arms (same seed):", same, "of", len(allg["control"]))
sameres = collections.Counter()
tk = {(q["matchup"], q["game"]): q for q in allg["timing"]}
for r in allg["control"]:
    q = tk[(r["matchup"], r["game"])]
    sameres[(r["result"] == q["result"], winner(r) == winner(q))] += 1
print("same seed, same result text:", sum(v for (a, b), v in sameres.items() if a), "of", len(allg["control"]), "; same winning faction:", sum(v for (a, b), v in sameres.items() if b))
# ---- E
print("\n## E. Combat observations (games of A replayed read-only)")
def per_arm(arm):
    obs = data[arm][1]
    g = list(obs.values())
    return g
hdr = "arm | games | first kill median s (none) | first army kill median s (none) | games with simultaneous-death ticks | total such ticks | units dying on them | ranged shots | landed | dead-target | other not landed (dome) | wasted damage | worker losses (slot0+slot1)"
print(hdr)
erows = []
for arm in ARMS:
    g = per_arm(arm)
    fk = [o["first_kill"] / TPS for o in g if o["first_kill"] >= 0]; fa = [o["first_army_kill"] / TPS for o in g if o["first_army_kill"] >= 0]
    sh = sum(o["shots"] for o in g); la = sum(o["landed"] for o in g); dt = sum(o["dead_target"] for o in g); ot = sum(o["other_unlanded"] for o in g)
    wd = sum(o["wasted_damage"] for o in g); wl = sum(sum(o["worker_losses"]) for o in g)
    st = sum(1 for o in g if o["simult_ticks"] > 0)
    print("%-8s %d | %.1f (%d) | %.1f (%d) | %d | %d | %d | %d | %d | %d (%.2f%%) | %d | %.0f | %d" % (arm, len(g), med(fk), len(g) - len(fk), med(fa), len(g) - len(fa), st,
          sum(o["simult_ticks"] for o in g), sum(o["simult_units"] for o in g), sh, la, dt, 100 * dt / max(sh, 1), ot, wd, wl))
    erows.append((arm, len(g), round(med(fk), 1), len(g) - len(fk), round(med(fa), 1), len(g) - len(fa), st, sum(o["simult_ticks"] for o in g), sum(o["simult_units"] for o in g), sh, la, dt, ot, round(wd), wl))
open(os.path.join(OUT, "combat_overall.csv"), "w").write("arm,games,first_kill_median_s,games_without_kill,first_army_kill_median_s,games_without_army_kill,games_with_simultaneous,simultaneous_ticks,simultaneous_units,ranged_shots,landed,dead_target,other_not_landed_dome,wasted_damage,worker_losses\n" + "\n".join(",".join(str(x) for x in r) for r in erows) + "\n")
# per-game E CSV
for arm in ARMS:
    with open(os.path.join(OUT, "games_%s.csv" % arm), "w") as f:
        f.write("matchup,game,slot0,slot1,result,end_tick,state_hash,first_kill,first_army_kill,simult_ticks,simult_units,shots,landed,dead_target,other_dome,wasted_damage,worker_losses0,worker_losses1,lost_value_60s_0,lost_value_60s_1,lost_value_120s_0,lost_value_120s_1,lost_value_300s_0,lost_value_300s_1,lost_value_600s_0,lost_value_600s_1,median_window_onesidedness\n")
        for o in sorted(data[arm][1].values(), key=lambda o: (o["matchup"], o["game"])):
            def lost(sec):
                lim = sec // 10
                return [sum(w[1 + s] for w in o["windows"] if w[0] < lim) for s in (0, 1)]
            ratios = [abs(w[1] - w[2]) / (w[1] + w[2]) for w in o["windows"] if w[1] + w[2] > 0]
            vals = [o["matchup"], o["game"], o["slot0"], o["slot1"], o["result"], o["end_tick"], format(int(o["state_hash"]), "016x"), o["first_kill"], o["first_army_kill"], o["simult_ticks"], o["simult_units"],
                    o["shots"], o["landed"], o["dead_target"], o["other_dome"], o["wasted_damage"], o["worker_losses"][0], o["worker_losses"][1]]
            for sec in (60, 120, 300, 600): vals += lost(sec)
            vals.append(round(med(ratios), 3) if ratios else "")
            f.write(",".join(str(x) for x in vals) + "\n")
# per faction E
print("\n## E per faction (a faction's seat in each game is read from slot0/slot1)")
print("arm faction | seat-games | worker losses of that faction | army value lost (all windows) | army value it killed (cross games) | first army kill median s | ranged shots by its units | dead-target share of those shots")
frows = []
for arm in ARMS:
    for f in FACT:
        wl = lost = killed = 0; fk = []; shots = dead = 0; wasted = 0.0; ng = 0
        for o in data[arm][1].values():
            for s in (0, 1):
                fac = o["slot%d" % s]
                if fac != f: continue
                ng += 1
                wl += o["worker_losses"][s]
                lost += sum(w[1 + s] for w in o["windows"]); killed += sum(w[2 - s] for w in o["windows"]) if o["slot0"] != o["slot1"] else 0
                if o["first_army_kill"] >= 0: fk.append(o["first_army_kill"] / TPS)
                for d, v in o["defs"].items():
                    if d.startswith(f + "."): shots += v[0]; dead += v[1]
        print("%-8s %-6s %3d | %4d | %7d | %7d | %.1f | %6d | %.2f%%" % (arm, f, ng, wl, lost, killed, med(fk), shots, 100 * dead / max(shots, 1)))
        frows.append((arm, f, ng, wl, lost, killed, round(med(fk), 1), shots, dead))
open(os.path.join(OUT, "combat_by_faction.csv"), "w").write("arm,faction,seat_games,worker_losses,army_value_lost,army_value_killed_in_cross_games,first_army_kill_median_s,ranged_shots_by_faction_units,dead_target_shots\n" + "\n".join(",".join(str(x) for x in r) for r in frows) + "\n")
# per unit type
print("\n## E per unit type (all games of the arm): shots, dead-target shots, damage dealt, kills credited")
udefs = sorted({d for a in ARMS for o in data[a][1].values() for d in o["defs"]})
urows = []
for d in udefs:
    line = [d]
    for arm in ARMS:
        v = [0, 0, 0, 0.0]
        for o in data[arm][1].values():
            if d in o["defs"]:
                for i in range(4): v[i] += o["defs"][d][i]
        line += [v[0], v[1], round(v[3]), v[2]]
    urows.append(line)
    sh0, dt0, dl0, k0, sh1, dt1, dl1, k1 = line[1:]
    print("%-22s control shots %6d dead %5d (%.1f%%) dealt %7d kills %4d | timing shots %6d dead %5d (%.1f%%) dealt %7d kills %4d" % (d, sh0, dt0, 100 * dt0 / max(sh0, 1), dl0, k0, sh1, dt1, 100 * dt1 / max(sh1, 1), dl1, k1))
open(os.path.join(OUT, "units.csv"), "w").write("definition,shots_control,dead_target_control,damage_dealt_control,kills_control,shots_timing,dead_target_timing,damage_dealt_timing,kills_timing\n" + "\n".join(",".join(str(x) for x in r) for r in urows) + "\n")
# windows: value traded by game-time bucket
print("\n## E army value lost by both sides per game-time bucket (sum over games / games alive in the bucket not corrected), and one-sidedness of ten-second windows")
for arm in ARMS:
    buckets = collections.Counter(); ones = []
    for o in data[arm][1].values():
        for w in o["windows"]:
            buckets[min(w[0] // 30, 7)] += w[1] + w[2]
            if w[1] + w[2] > 0: ones.append(abs(w[1] - w[2]) / (w[1] + w[2]))
    print(arm, {"%d-%ds" % (k * 300, k * 300 + 300) if k < 7 else "2100s+": v for k, v in sorted(buckets.items())}, "windows with a death", len(ones), "median one-sidedness", round(med(ones), 3), "share fully one-sided", round(sum(1 for x in ones if x == 1) / max(len(ones), 1), 3))

# ---- paired by seed: the same derived seed in both arms (the games diverge at once, so this pairs the opening luck, not the play)
print("\n## Paired by seed (192 pairs; the games are different games after the first divergence)")
def binom_two_sided(k, n):
    # Exact two-sided sign test p-value with p = 0.5.
    if n == 0: return 1.0
    pk = [math.comb(n, i) / 2 ** n for i in range(n + 1)]
    return min(1.0, sum(x for x in pk if x <= pk[k] + 1e-15))
ctl = {(r["matchup"], r["game"]): r for r in data["control"][0]}; tim = {(r["matchup"], r["game"]): r for r in data["timing"][0]}
flow = collections.Counter()
for k in sorted(ctl):
    a, b = winner(ctl[k]), winner(tim[k])
    if a != b: flow[(a, b)] += 1
print("games whose winning faction changed with the timing table (control winner -> timing winner):", dict(flow), "total", sum(flow.values()))
net = collections.Counter()
for (a, b), v in flow.items(): net[b] += v; net[a] -= v
print("net games won per faction, timing minus control (cross and mirror games together; a mirror game always has the same winner faction):", dict(net))
for f in FACT:
    gain = sum(v for (a, b), v in flow.items() if b == f and a != f); lose = sum(v for (a, b), v in flow.items() if a == f and b != f)
    print("  %-6s gained %2d lost %2d sign-test p=%.3f" % (f, gain, lose, binom_two_sided(min(gain, lose), gain + lose)))
import random
rng = random.Random(20261215)
def pair_stat(name, fn):
    d = [fn(tim[k], data["timing"][1][k]) - fn(ctl[k], data["control"][1][k]) for k in sorted(ctl)]
    boot = sorted(statistics.mean(rng.choice(d) for _ in d) for _ in range(2000))
    print("  %-34s mean paired difference (timing - control) %+8.3f  bootstrap 95%% [%+.3f, %+.3f]  median %+.3f  more in timing %d / less %d" % (name, statistics.mean(d), boot[50], boot[1949], statistics.median(d), sum(1 for x in d if x > 0), sum(1 for x in d if x < 0)))
ctl_obs = {k: data["control"][1][k] for k in data["control"][1]}
pair_stat("game length (s)", lambda r, o: r["end_tick"] / TPS)
pair_stat("dead-target share of ranged shots (%)", lambda r, o: 100 * o["dead_target"] / max(o["shots"], 1))
pair_stat("dead-target shots per game", lambda r, o: o["dead_target"])
pair_stat("first kill (s)", lambda r, o: o["first_kill"] / TPS if o["first_kill"] >= 0 else 0)
pair_stat("worker losses per game (both slots)", lambda r, o: sum(o["worker_losses"]))
pair_stat("simultaneous-death ticks per game", lambda r, o: o["simult_ticks"])
pair_stat("army value lost per game (both slots)", lambda r, o: sum(w[1] + w[2] for w in o["windows"]))
