# rts/docs/reports/skirmish_cpu/timing_ab/analyze_predict.py: comparison C of the timing A/B. Copies out of predict.md of both arms (sweep and held-out) the PREDICT line, the unmodelled-mechanic table (eligible fight counts by mechanic) and the bar table, and writes predict_mechanics.csv. Usage: python3 -I analyze_predict.py <scratch folder> <out csv>
import sys, os, re
S, out = sys.argv[1:3]
rows = []
for label, sub, log in (("sweep (fire_faction.json, 4 factions)", "predict", "predict.log"), ("held-out (heldout2.json, Skai+Water)", "heldout_predict", "heldout_predict.log")):
    for arm in ("control", "timing"):
        md = open(os.path.join(S, arm, sub, "predict.md")).read().split("\n")
        line = [l for l in open(os.path.join(S, arm, log)) if l.startswith("PREDICT ")][0].strip()
        print("\n### %s, %s\n%s" % (label, arm, line))
        i = next(k for k, l in enumerate(md) if l.startswith("## By unmodelled mechanic"))
        print("| mechanic | present: decided fights | present: accuracy | absent: accuracy | only: decided | only: accuracy |\n| --- | ---: | ---: | ---: | ---: | ---: |")
        for l in md[i:]:
            if l.startswith("## Calibration"): break
            m = re.match(r"^\| (\w+) \| (.*) \|$", l)
            if m and m.group(1) not in ("mechanic",) and not l.startswith("| ---"):
                print(l); rows.append((label.split(" ")[0], arm, m.group(1), *[c.strip() for c in m.group(2).split("|")]))
        bars = [l for l in md if re.match(r"^\| B[0-9] \|", l)]
        for l in bars: print(l)
        dec = [l for l in md if l.startswith("**Decision")]
        print(dec[0] if dec else "")
open(out, "w").write("set,arm,mechanic,present_decided,present_accuracy,absent_accuracy,only_decided,only_accuracy\n" + "\n".join(",".join(r) for r in rows if len(r) == 8) + "\n")
