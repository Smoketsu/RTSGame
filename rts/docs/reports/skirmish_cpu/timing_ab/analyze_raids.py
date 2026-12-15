# rts/docs/reports/skirmish_cpu/timing_ab/analyze_raids.py: comparison D of the timing A/B. Reads raid_<faction>.jsonl of both arms (--response --seeds 8 --raid-observe) and writes raids.csv plus a text table: both-check passes, completed-coverage passes, workers killed, worst-wave loss, identical final hashes. Usage: python3 -I analyze_raids.py <scratch folder> <out csv>
import sys, json, os
S, out = sys.argv[1:3]
rows = []
print("faction | arm | games | both checks passed | completed_coverage passed | workers killed (sum of the legacy-window kills, both waves) | worst-wave loss (max over games) | distinct final hashes")
per = {}
for f in ("skai", "water", "earth", "fire"):
    for arm in ("control", "timing"):
        recs = [json.loads(l) for l in open(os.path.join(S, arm, "raid_%s.jsonl" % f))]
        passed = sum(1 for r in recs if r["passed"])
        cov = sum(1 for r in recs if r["raid_observation"]["completed_coverage"]["passed"])
        killed = sum(w["workers_killed_in_window"] for r in recs for w in r["raid_observation"]["waves"])
        worst = max(int(next(p["metric"] for p in r["parts"] if p["number"] == 2).split("=")[1]) for r in recs)
        hashes = len({r["final_hash"] for r in recs})
        print("%-6s %-8s %d | %d | %d | %d | %d | %d" % (f, arm, len(recs), passed, cov, killed, worst, hashes))
        rows.append((f, arm, len(recs), passed, cov, killed, worst, hashes, sorted({r["content_digest"] for r in recs})[0]))
        per[(f, arm)] = {r["game"]: r for r in recs}
    same = sum(1 for g in per[(f, "control")] if per[(f, "control")][g]["final_hash"] == per[(f, "timing")][g]["final_hash"])
    print("  %s: games with the same final hash in both arms: %d of 8" % (f, same))
open(out, "w").write("faction,arm,games,both_checks_passed,completed_coverage_passed,workers_killed,worst_wave_loss,distinct_final_hashes,content_digest\n" + "\n".join(",".join(str(x) for x in r) for r in rows) + "\n")
