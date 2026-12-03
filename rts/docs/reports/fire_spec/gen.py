# rts/docs/reports/fire_spec/gen.py
# Builds the scratch data set of the Fire spec measurement (rts/docs/specs/fire_faction.md section 4): a copy of rts/data plus a Fire
# faction with mechanic "none" and the role frames of frames.json, and a --fights settings file. Scratch only; nothing it writes is committed
# except the record in sweep/. Usage: python3 -I gen.py <rts/data> <frames.json> <output folder>
import json
import os
import shutil
import sys


def load(path):
    # JSON with whole-line // comments (the house format).
    return json.loads("\n".join(line for line in open(path) if not line.lstrip().startswith("//")))


data_src, frames_path, out_root = sys.argv[1], sys.argv[2], sys.argv[3]
# The frames: HQ ID, combat frame IDs, compositions, unit fields.
variant = load(frames_path)
out = os.path.join(out_root, "data")
if os.path.exists(out):
    shutil.rmtree(out)
shutil.copytree(data_src, out)
os.makedirs(os.path.join(out, "units", "fire"))
ids = []
for uid, fields in variant["units"].items():
    unit = {"$schema_version": 1, "$doc": "scratch", "id": uid, "display_name": uid.split(".")[1], "faction_id": "fire",
            "kind": "unit", "layer": "ground"}
    unit.update(fields)
    json.dump(unit, open(os.path.join(out, "units", "fire", uid.split(".")[1] + ".json"), "w"), indent=1)
    ids.append(uid)
faction = {"$schema_version": 1, "$doc": "scratch", "id": "fire", "display_name": "Fire", "mechanic_id": "none",
           "hq_unit": variant["hq"], "units": ids}
json.dump(faction, open(os.path.join(out, "factions", "fire.json"), "w"), indent=1)
# The 16 existing combat units and the three existing AI compositions, as in rts/data/scripts/fights/earth_faction.json.
enemies = ["skai.windrunner", "skai.talon_archer", "skai.stormcaller", "skai.roc_rider", "skai.thunderhead",
           "water.reef_runner", "water.grasper", "water.shellback", "water.spoutling", "water.ink_lobber", "water.leviathan",
           "earth.sentinel", "earth.bruiser", "earth.lancer", "earth.guardian", "earth.siege_beast"]
comps = [{"id": "water_ai_mix", "units": {"water.grasper": 3, "water.shellback": 1, "water.ink_lobber": 1, "water.spoutling": 1}},
         {"id": "skai_ai_mix", "units": {"skai.windrunner": 3, "skai.talon_archer": 2, "skai.roc_rider": 1, "skai.stormcaller": 1}},
         {"id": "earth_ai_mix", "units": {"earth.bruiser": 11, "earth.lancer": 1, "earth.sentinel": 1}}]
lines = []
for line in open(os.path.join(data_src, "scripts", "fights", "earth_faction.json")).read().splitlines():
    key = line.strip()
    if key.startswith('"units"'):
        line = '  "units": ' + json.dumps(enemies + variant["combat"]) + ','
    elif key.startswith('"compositions"'):
        line = '  "compositions": ' + json.dumps(comps + variant["comps"]) + ','
    elif key.startswith('"cases"'):
        line = '  "cases": [ { "id": "flat", "kind": "flat", "army_values": ' + json.dumps(variant.get("values", [750, 1500])) + ' } ],'
    lines.append(line)
open(os.path.join(out, "scripts", "fights", "fire_scratch.json"), "w").write("\n".join(lines) + "\n")
print(out)
