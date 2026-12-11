# rts/docs/reports/water_strength/mixfights.py
# P-013 fight table from the scratch sweep of fights_p013.json: for every Water side (single unit or composition) against each opponent's
# real game mix (skai_game_vw, fire_game_vw, earth_game_vw) at 1500, Water's margin (Water's value left minus the opponent's): flat as the
# mean of both seats, and flooded split by seat (the fight tool gives the flood to seat 1, so Water in seat 1 fights on its own water and
# Water in seat 0 fights on enemy water). Part of rts/docs/reports/water_strength; reads fights.jsonl, writes nothing.
# Usage: python3 mixfights.py <fights.jsonl>
import json
import sys

# Opponent sides: the real game mixes against Water.
OPPONENTS = ["skai_game_vw", "fire_game_vw", "earth_game_vw"]


def main():
    fights = [json.loads(line) for line in open(sys.argv[1], encoding="utf-8")]
    # Water sides seen in the sweep, units first then compositions, in first-seen order.
    sides = []
    for f in fights:
        for seat in ("seat0", "seat1"):
            if f[seat].startswith("water") and f[seat] not in sides:
                sides.append(f[seat])
    print("| Water side | " + " | ".join("vs %s flat / own flood / enemy flood" % o for o in OPPONENTS) + " |")
    print("| --- | " + " | ".join("---" for _ in OPPONENTS) + " |")
    for side in sides:
        cells = []
        for opp in OPPONENTS:
            flat, own, enemy = [], [], []
            for f in fights:
                if f["army_value"] != 1500:
                    continue
                if (f["seat0"], f["seat1"]) == (side, opp):
                    m = f["left0"] - f["left1"]
                    (flat if f["case"] == "flat" else enemy if f["case"] == "flooded" else []).append(m)
                elif (f["seat0"], f["seat1"]) == (opp, side):
                    m = f["left1"] - f["left0"]
                    (flat if f["case"] == "flat" else own if f["case"] == "flooded" else []).append(m)
            fmt = lambda xs: "%+.2f" % (sum(xs) / len(xs)) if xs else "-"
            cells.append("%s / %s / %s" % (fmt(flat), fmt(own), fmt(enemy)))
        print("| %s | %s |" % (side, " | ".join(cells)))


if __name__ == "__main__":
    main()
