# rts/docs/reports/water_strength/make_variants.py
# Builds the scratch data copies of P-013 (Is Water too weak?): one copy of rts/data per variant under <scratch>/data_<variant>, each
# differing from rts/data only where the variant table below says. Roster variants edit only the "water" plan of ai/aggressive_s5.json
# (the plan composition and the composition of all four Water openings, plus the listed extra keys), so the opponent plays the shipped
# plan; "noreef" also edits the Tidepool's trains list, "cmoff" switches the counter-mix off for every faction (the key is profile-wide),
# "floodoff" and "dry100" are the mechanic and terrain probes. Part of rts/docs/reports/water_strength; measurement only, never writes
# inside the repository.
# Usage: python3 make_variants.py <repository root> <scratch dir> [variant ...]   (no variant = all)
import json
import os
import re
import shutil
import sys

# Water plan compositions per variant: unit ID to integer weight (0 to 100). None = keep the shipped compositions.
COMPOSITIONS = {
    "ctl": None,
    "spout": {"water.spoutling": 50, "water.grasper": 20, "water.shellback": 10, "water.ink_lobber": 10, "water.reef_runner": 10},
    "grasp": {"water.grasper": 60, "water.shellback": 10, "water.spoutling": 10, "water.ink_lobber": 10, "water.reef_runner": 10},
    "shell": {"water.shellback": 50, "water.grasper": 20, "water.spoutling": 10, "water.ink_lobber": 10, "water.reef_runner": 10},
    "even": {"water.grasper": 15, "water.shellback": 15, "water.ink_lobber": 15, "water.spoutling": 15, "water.reef_runner": 15, "water.leviathan": 15},
    "aa": {"water.spoutling": 40, "water.leviathan": 20, "water.shellback": 20, "water.grasper": 10, "water.reef_runner": 10},
    "noreef": {"water.grasper": 30, "water.shellback": 10, "water.ink_lobber": 10, "water.spoutling": 10},
    "cmoff": None,
    "best": {"water.grasper": 40, "water.shellback": 30, "water.leviathan": 20, "water.spoutling": 10},
    "cmbest": {"water.grasper": 40, "water.shellback": 30, "water.leviathan": 20, "water.spoutling": 10},
    "floodoff": None,
    "dry100": None,
}

# Extra lines inserted into the Water plan just before "predictor_kite_factor", per variant. Each is one JSON member line.
EXTRA_PLAN_LINES = {
    "even": ['"support_units": { "water.tidecaller": 12 },'],
    "aa": ['"min_anti_air_share": 0.4,'],
}


def water_block(text):
    """Returns (start, end) character offsets of the Water plan inside the profile text: from the line '"water": {' under
    "factions" to the line '"earth": {' that follows it."""
    start = text.index('\n    "water": {')
    end = text.index('\n    "earth": {', start)
    return start, end


def edit_profile(path, variant):
    """Applies the variant's profile edits to the scratch copy of aggressive_s5.json at path."""
    with open(path, encoding="utf-8") as handle:
        text = handle.read()
    start, end = water_block(text)
    block = text[start:end]
    mix = COMPOSITIONS.get(variant)
    if mix is not None:
        new = '"composition": ' + json.dumps(mix).replace("{", "{ ").replace("}", " }")
        # Every composition line in the Water block: the plan's and the four openings'. Count checked below.
        block, count = re.subn(r'"composition": \{[^}]*\}', new, block)
        assert count == 5, f"expected 5 Water compositions, found {count}"
    for line in EXTRA_PLAN_LINES.get(variant, []):
        key = line.split('"')[1]
        if key == "support_units":
            block, count = re.subn(r'"support_units": \{\},', line, block)
            assert count == 1
        else:
            block, count = re.subn(r'(\n\s*)("predictor_kite_factor")', r'\1' + line.replace("\\", "\\\\") + r'\1\2', block)
            assert count == 1
    if mix is not None and "water.leviathan" in mix:
        # The Leviathan needs a Reef Workshop; only the leviathan_tech opening builds one, so every other Water build order gets one at 16
        # supply (its last step), which keeps the strict order. Count checked below.
        def add_workshop(match):
            body = match.group(2)
            if "water.reef_workshop" in body:
                return match.group(0)
            return match.group(1) + body + ",\n" + match.group(4) + '  { "structure": "water.reef_workshop", "count": 1, "at_supply_used": 16 }' + match.group(3)
        block, count = re.subn(r'("build_order": \[)(.*?)(\n(\s*)\])', add_workshop, block, flags=re.S)
        assert count == 5, count
    if variant == "noreef":
        # The scout must be a unit the faction trains; with the Reef Runner gone the plan has no trained scout (the key is optional).
        block, count = re.subn(r'\n\s*//[^\n]*\n\s*"scout_unit": "water.reef_runner",', "", block)
        assert count == 1
    text = text[:start] + block + text[end:]
    if variant in ("cmoff", "cmbest"):
        # Counter-mix and the three switches that require it, profile-wide (both seats).
        for key in ("use_counter_mix", "use_tech_on_demand", "use_rare_priority", "use_predictor_mix"):
            text, count = re.subn(r'"%s": true' % key, '"%s": false' % key, text)
            assert count == 1, key
        # The predictor kite factor is read only by the predictor mix and must be 1 (off) without it; 1 is also what the key's absence means.
        text, count = re.subn(r'"predictor_kite_factor": 0\.4', '"predictor_kite_factor": 1', text)
        assert count == 3, count
    with open(path, "w", encoding="utf-8") as handle:
        handle.write(text)


def replace_in(path, old, new):
    """Replaces exactly one occurrence of old by new in the file at path."""
    with open(path, encoding="utf-8") as handle:
        text = handle.read()
    assert text.count(old) == 1, (path, old)
    with open(path, "w", encoding="utf-8") as handle:
        handle.write(text.replace(old, new))


def make(repo, scratch, variant):
    """Copies rts/data to <scratch>/data_<variant> and applies the variant."""
    target = os.path.join(scratch, "data_" + variant)
    if os.path.exists(target):
        shutil.rmtree(target)
    shutil.copytree(os.path.join(repo, "rts", "data"), target)
    edit_profile(os.path.join(target, "ai", "aggressive_s5.json"), variant)
    if variant == "noreef":
        replace_in(os.path.join(target, "units", "water", "tidepool.json"),
                   '"trains": ["water.spoutling", "water.grasper", "water.reef_runner", "water.tidecaller"]',
                   '"trains": ["water.spoutling", "water.grasper", "water.tidecaller"]')
    if variant == "floodoff":
        for name in ("tidepool", "grand_shell", "tidecaller"):
            path = os.path.join(target, "units", "water", name + ".json")
            with open(path, encoding="utf-8") as handle:
                text = handle.read()
            text, count = re.subn(r'"flood_source_output_per_second": [0-9.]+', '"flood_source_output_per_second": 0', text)
            assert count == 1, name
            with open(path, "w", encoding="utf-8") as handle:
                handle.write(text)
    if variant == "dry100":
        replace_in(os.path.join(target, "tuning", "terrain.json"), '"water_unit_dry_speed_multiplier": 0.85', '"water_unit_dry_speed_multiplier": 1.0')
    return target


if __name__ == "__main__":
    # Repository root and scratch folder from the command line.
    repo, scratch = sys.argv[1], sys.argv[2]
    # Variants to build: the arguments, else all.
    names = sys.argv[3:] or list(COMPOSITIONS)
    for name in names:
        print(name, make(repo, scratch, name))
