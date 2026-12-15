# rts/docs/reports/water_strength_2/scripts/apply_a.py
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
# Applies P-013 option A to profiles in place: the text edit is make_variants.edit_profile(path, "aa"); then comment lines are added.
import sys, re
sys.path.insert(0, "rts/docs/reports/water_strength")
import make_variants as mv

COMP_COMMENT = ("// Army mix as integer weights per unit ID{until}. Unit: weight. Range: 0 to 100 each, at least one above 0. "
                "Source: P-013 option A (approved 14 Dec 2026): Spoutling 40, Leviathan 20, Shellback 20, Pummeler 10, Reef Runner 10, an anti-air-leaning plan; placeholder.")
STEP_COMMENT = ("// P-013 option A (approved 14 Dec 2026): Reef Workshop, kept once supply used reaches 16, the last step; it unlocks the Leviathan the new mix trains. "
                "Unit: structure ID, structures (1), supply (16). Source: P-013 option A; placeholder.")
AA_COMMENT = ("// Rule AI-1: least share of the mix weight on units whose weapon can target air once enemy flyers are in the model. Unit: fraction. Range: 0 to 0.9 (absent = off). "
              "Source: P-013 option A (approved 14 Dec 2026); placeholder.")

def run(path):
    mv.edit_profile(path, "aa")
    text = open(path, encoding="utf-8").read()
    s, e = mv.water_block(text)
    b = text[s:e]
    lines = b.split("\n")
    out = []
    for i, l in enumerate(lines):
        st = l.strip()
        ind = l[:len(l) - len(l.lstrip())]
        if st.startswith('"composition":'):
            until = " until handover_seconds" if len(ind) > 8 else ""
            assert out[-1].strip().startswith("//")
            out[-1] = ind + COMP_COMMENT.format(until=until)
        elif st.startswith('{ "structure": "water.reef_workshop", "count": 1, "at_supply_used": 16 }') and out[-1].rstrip().endswith(","):
            # new step only where the previous line is a comma-ended step and the one before is not the leviathan opening's own
            if not (len(out) >= 1 and "reef_workshop" in out[-2]):
                out.append(ind + STEP_COMMENT)
        elif st == '"min_anti_air_share": 0.4,':
            # move above the predictor comment line
            pred_comment = out.pop()
            assert pred_comment.strip().startswith("// Predictor mix only")
            out.append(ind + AA_COMMENT)
            out.append(l)
            out.append(pred_comment)
            continue
        out.append(l)
    text = text[:s] + "\n".join(out) + text[e:]
    open(path, "w", encoding="utf-8").write(text)

for p in sys.argv[1:]:
    run(p)
    print("edited", p)
