# rts/docs/reports/skirmish_cpu/raid_observation/analyze.py
# Reads the --out files of the control runs (observation off) and of the observed runs (--raid-observe), checks that every legacy record is byte-identical, and writes the per-raid CSV and the
# per-profile, per-faction summary used by README.md. Usage: python3 -I analyze.py <control dir> <observed dir> <csv out> <summary out>. Inputs: <profile>-<faction>.json (JSON Lines).
# Tick rate is 20 ticks per second (the shipped data). Outputs are plain text; nothing here feeds back into a game.
import json, sys, statistics, os

TPS = 20  # ticks per second of the shipped data. Unit: ticks per second.
PROFILES = ["aggressive_s5", "aggressive_s5_rxdd", "aggressive_s5_rxdb"]  # historical control, Standard, diagnostic comparison.

def load(path):
    # Lines of one --out file, raw text and parsed.
    rows = []
    for line in open(path, encoding="utf-8").read().split("\n"):
        if line.strip():
            rows.append((line, json.loads(line)))
    return rows

def tick(member):
    # Tick of an observed time member, or None when it is {"unavailable": ...}.
    return member.get("tick") if isinstance(member, dict) else None

def med(values):
    # Median of a list, or None when empty.
    return statistics.median(values) if values else None

def s(ticks):
    # Ticks as seconds with one decimal, or "NA".
    return "NA" if ticks is None else "%.1f" % (ticks / TPS)

def main(control, observed, csv_out, summary_out, factions):
    csv = ["profile,faction,game,seed,legacy_passed,p1_proximity,p2_losses,coverage_passed,coverage_reason,final_hash,wave,depot,exposure_s,visible_to_ai_at_exposure,first_visible_anywhere_rel_s,first_visible_rel_s,first_build_order_rel_s,first_foundation_rel_s,first_completion_rel_s,first_eligible_rel_s,first_shot_rel_s,first_evac_order_rel_s,first_resumed_deposit_rel_s,first_deposit_by_evacuated_rel_s,longest_deposit_gap_s,exposed,killed,building,idle_or_moving,gathering_or_carrying,evacuated,completed_engaging_at_deadline,income_before,income_window,income_after,kills_before_any_order,kills_builder_travel,kills_construction,kills_after_completion,kills_after_evacuation_order,kills_no_milestone_ever,kills_defence_in_place_at_exposure"]
    out = []
    identical = 0
    total = 0
    for p in PROFILES:
        for f in factions:
            a = load(os.path.join(control, "%s-%s.json" % (p, f)))
            b = load(os.path.join(observed, "%s-%s.json" % (p, f)))
            agg = {"games": 0, "legacy": 0, "cov": 0, "cov_na": 0, "raids": 0, "exposed": 0, "killed": 0, "evac": 0, "lat": [], "travel": [], "build": [], "afterevac": [], "buckets": [0, 0, 0, 0, 0, 0, 0], "preexisting": 0, "gap": [], "inc": [], "waves": {}, "noorder": 0, "unres": 0, "unres_workers": 0, "hist": 0, "st_building": 0, "st_idle": 0, "st_busy": 0, "vis": 0, "vany": [], "never_completed": 0, "no_shot": 0, "built_foundation": 0, "completed": 0}
            for (ra, ja), (rb, jb) in zip(a, b):
                total += 1
                stripped = rb[: rb.index(',"raid_observation":')] + "}"
                identical += 1 if stripped == ra else 0
                obs = jb["raid_observation"]
                cov = obs["completed_coverage"]
                agg["games"] += 1
                agg["legacy"] += 1 if jb["passed"] else 0
                agg["cov"] += 1 if cov["passed"] is True else 0
                agg["cov_na"] += 1 if cov["passed"] is None else 0
                incs = {w["wave"]: w for w in obs["waves"]}
                for w in obs["waves"]:
                    agg["waves"].setdefault(w["wave"], []).append((w["income_before"], w["income_window"], w["income_after"]))
                for r in obs["raids"]:
                    e = r["first_exposure"]["tick"]
                    def rel(name):
                        t = tick(r[name])
                        return None if t is None else t - e
                    bo, fo, co, el, sh, ev, rd = (rel(n) for n in ["first_build_order", "first_foundation", "first_completion", "first_eligible_target", "first_defensive_shot", "first_evacuation_order", "first_resumed_deposit"])
                    vis = rel("first_visible")
                    vany = rel("first_visible_anywhere")
                    ae = rel("first_deposit_by_evacuated_worker")
                    # Build orders at or after the exposure (a tower ordered before the raid is "already in place", not a reaction).
                    reactive = [t - e for t in r["build_order_ticks"] if t >= e]
                    ro = min(reactive) if reactive else None
                    orders = [x for x in (ro, ev) if x is not None]
                    first_order = min(orders) if orders else None
                    covered_at_exposure = r["coverage"].get("completed_engaging_at_exposure", 0) if "completed_engaging_at_exposure" in r["coverage"] else 0
                    # Reactive chain: the first defence whose foundation was placed at or after the first reactive build order (or the exposure), with its completion.
                    chain = sorted((d["foundation_tick"] - e, None if d["completed_tick"] is None else d["completed_tick"] - e) for d in r["coverage"].get("defences", []) if d["foundation_tick"] - e >= (ro if ro is not None else 0))
                    rf = chain[0][0] if chain and ro is not None else None
                    rc = chain[0][1] if chain and ro is not None else None
                    # Milestones relative to the exposure; the latest one at or before a death names the stage the worker died in.
                    miles = [(t, n) for t, n in ((ev, "after_evacuation_order"), (ro, "builder_travel"), (rf, "construction"), (rc, "after_completion")) if t is not None]
                    miles.sort()
                    buckets = [0, 0, 0, 0, 0, 0, 0]
                    names = ["before_any_order", "builder_travel", "construction", "after_completion", "after_evacuation_order", "no_milestone_ever", "defence_in_place_at_exposure"]
                    for k in r["workers"]["killed_ticks"]:
                        d = k - e
                        stage = None
                        for t, n in miles:
                            if t <= d:
                                stage = n
                        if covered_at_exposure > 0:
                            stage = "defence_in_place_at_exposure"
                        elif not miles:
                            stage = "no_milestone_ever"
                        elif stage is None:
                            stage = "before_any_order"
                        buckets[names.index(stage)] += 1
                    for i in range(7):
                        agg["buckets"][i] += buckets[i]
                    agg["raids"] += 1
                    agg["unres"] += 0 if r["depot_status"] == "resolved" else 1
                    agg["unres_workers"] += 0 if r["depot_status"] == "resolved" else r["workers"]["exposed"]
                    agg["hist"] += r["workers"]["assignment_from_history"]
                    agg["st_building"] += r["workers"]["building"]
                    agg["st_idle"] += r["workers"]["idle"]
                    agg["st_busy"] += r["workers"]["gathering_or_carrying"]
                    agg["vis"] += 1 if r["visible_to_ai_at_exposure"] else 0
                    if vany is not None:
                        agg["vany"].append(vany)
                    agg["exposed"] += r["workers"]["exposed"]
                    agg["killed"] += r["workers"]["killed"]
                    agg["evac"] += r["workers"]["evacuated"]
                    agg["preexisting"] += 1 if covered_at_exposure > 0 else 0
                    if first_order is not None:
                        agg["lat"].append(first_order)
                    else:
                        agg["noorder"] += 1
                    if ro is not None and rf is not None:
                        agg["travel"].append(rf - ro)
                    if rf is not None and rc is not None:
                        agg["build"].append(rc - rf)
                    if rf is not None:
                        agg["built_foundation"] += 1
                        if rc is None:
                            agg["never_completed"] += 1
                    if ev is not None and ae is not None:
                        agg["afterevac"].append(ae - ev)
                    gap = r["longest_deposit_gap_s"]
                    if isinstance(gap, (int, float)):
                        agg["gap"].append(gap)
                    cov_n = r["coverage"].get("completed_engaging_at_deadline") if "completed_engaging_at_deadline" in r["coverage"] else ""
                    w = incs[r["wave"]]
                    csv.append(",".join(str(x) for x in [p, f, ja["game"], ja["seed"], str(ja["passed"]).lower(), str(ja["parts"][0]["passed"]).lower(), str(ja["parts"][1]["passed"]).lower(), cov["passed"], cov["reason"], ja["final_hash"], r["wave"], r["depot"], s(e), str(r["visible_to_ai_at_exposure"]).lower(), s(vany), s(vis), s(bo), s(fo), s(co), s(el), s(sh), s(ev), s(rd), s(None if tick(r["first_deposit_by_evacuated_worker"]) is None else tick(r["first_deposit_by_evacuated_worker"]) - e), r["longest_deposit_gap_s"], r["workers"]["exposed"], r["workers"]["killed"], r["workers"]["building"], r["workers"]["idle"], r["workers"]["gathering_or_carrying"], r["workers"]["evacuated"], cov_n, w["income_before"], w["income_window"], w["income_after"]] + buckets))
            out.append("%s %s: games=%d legacy_pass=%d coverage_pass=%d coverage_unavailable=%d raids=%d seen_by_ai_at_exposure=%d first_seen_anywhere_vs_exposure_median=%ss unresolved_records=%d (workers %d) from_last_assignment=%d status_at_exposure[building,idle_or_moving,gathering_or_carrying]=[%d,%d,%d] exposed=%d killed=%d evacuated=%d | first reactive order (build or evacuation) after exposure median=%ss (n=%d, no order=%d) | reactive order->foundation median=%ss (n=%d) | reactive foundation->completion median=%ss (n=%d) | reactive foundations=%d never_completed=%d | evacuation order->first deposit by an evacuated worker median=%ss (n=%d) | longest deposit gap median=%ss | exposures with a completed engaging defence already in place=%d | kills by stage [before_any_order, builder_travel, construction, after_completion, after_evacuation_order, no_milestone_ever, defence_in_place_at_exposure]=%s"
                       % (p, f, agg["games"], agg["legacy"], agg["cov"], agg["cov_na"], agg["raids"], agg["vis"], s(med(agg["vany"])), agg["unres"], agg["unres_workers"], agg["hist"], agg["st_building"], agg["st_idle"], agg["st_busy"], agg["exposed"], agg["killed"], agg["evac"], s(None if med(agg["lat"]) is None else med(agg["lat"])), len(agg["lat"]), agg["noorder"], s(med(agg["travel"])), len(agg["travel"]), s(med(agg["build"])), len(agg["build"]), agg["built_foundation"], agg["never_completed"], s(med(agg["afterevac"])), len(agg["afterevac"]), "NA" if med(agg["gap"]) is None else "%.1f" % med(agg["gap"]), agg["preexisting"], agg["buckets"]))
            out.append("    common income per wave, median over all games [minute before the wave, minute from the wave start, the next minute (wave 1 is cut off by the end of the 330 s run: 30 s)]: " + "; ".join("wave %d=%s" % (k, [med([x[i] for x in v]) for i in range(3)]) for k, v in sorted(agg["waves"].items())))
    out.insert(0, "legacy records byte-identical with the observation on: %d of %d" % (identical, total))
    open(csv_out, "w", encoding="utf-8").write("\n".join(csv) + "\n")
    open(summary_out, "w", encoding="utf-8").write("\n".join(out) + "\n")
    print("\n".join(out))

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5].split(",") if len(sys.argv) > 5 else ["skai", "water"])
