# rts/docs/reports/skirmish_cpu/water_wave/seedcheck.py
# Seed freshness checker of rts/docs/specs/ai_water_wave.md section 5.4 (method of reports/skirmish_cpu/raid_exposure/README.md and safe_build/PREDECLARED.md, "Seeds"). Run with
#   python3 -I seedcheck.py <repository root> <candidate base seed> [<candidate base seed> ...]
# It collects the spent numbers (every integer of 4 or more digits on any line mentioning "seed" under rts/docs, rts/tools, rts/tests and rts/data/scripts/ai_eval/ai_eval.json of the working tree and of
# the fetched review branches below, plus the numbers the coordinator listed), derives the game seeds of each spent number for games 0 to 71 of every <a>_vs_<b> of the four factions on prototype_1v1 and
# greybox_1v1 and of the raid script stems, and reports for each candidate whether its own derived seeds (GameSeed(B, prototype_1v1, cell, p), p 0 to 23, of the four cells of the water_wave evaluation)
# collide with them. GameSeed is SeedDerivation.cs: FNV-1a 64 of map + "/" + matchup, xor base and index, SplitMix64 finaliser, all mod 2^64. Needs numpy.
import re
import subprocess
import sys

import numpy as np

# Mask of 64 bits.
M = (1 << 64) - 1
# Factions of the data set, in the order of the earlier checkers.
FACS = ("skai", "water", "earth", "fire")
# The four cells of the water_wave evaluation (spec 5.1).
EVAL_CELLS = ("skai_vs_water", "fire_vs_water", "earth_vs_water", "water_vs_water")
# Branches whose seed lines count as spent when the ref has been fetched (spec 5.4, plus flood-balance and timing-ab, which run beside this evaluation).
BRANCHES = ("p013-water", "flood-rules-fix", "timing-ab", "art-v18", "flood-balance")
# Numbers spent by earlier runs or never to be used (coordinator's list of 15 Dec 2026, spec 5.4).
LISTED = {1234, 5551, 20261117, 20261127, 20261201, 20261203, 20261205, 20261207, 20261209, 20261211, 20261213, 31337, 8086, 6150241, 20261026, 20261118, 7701042219, 9317408256421, 5290317746113,
          4417268905531, 6083519274027, 7105284639182, 8836402715593, 3951846027715, 4829371650284, 6428197350846, 20261128, 20261219, 20261223}


def fnv(text):
    """FNV-1a 64 of the UTF-8 text."""
    h = 0xCBF29CE484222325
    for b in text.encode():
        h = ((h ^ b) * 0x100000001B3) & M
    return h


def game_seed(base, mp, mu, g):
    """SeedDerivation.GameSeed(base, map, matchup, game)."""
    x = base ^ fnv(mp + "/" + mu) ^ g
    z = (x + 0x9E3779B97F4A7C15) & M
    z = ((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9) & M
    z = ((z ^ (z >> 27)) * 0x94D049BB133111EB) & M
    return z ^ (z >> 31)


def vec_seeds(bases, mp, mu, games):
    """GameSeed of many bases for games 0 to games - 1, as a flat uint64 array."""
    b = np.array(bases, dtype=np.uint64)[:, None]
    g = np.arange(games, dtype=np.uint64)[None, :]
    x = b ^ np.uint64(fnv(mp + "/" + mu)) ^ g
    with np.errstate(over="ignore"):
        z = x + np.uint64(0x9E3779B97F4A7C15)
        z = (z ^ (z >> np.uint64(30))) * np.uint64(0xBF58476D1CE4E5B9)
        z = (z ^ (z >> np.uint64(27))) * np.uint64(0x94D049BB133111EB)
        z = z ^ (z >> np.uint64(31))
    return z.ravel()


def cells():
    """Every (map, matchup) whose seeds count as spent: the raid script stems and all faction pairs on both maps."""
    out = [("prototype_1v1", "response_worker_raid_" + f) for f in FACS]
    for mp in ("prototype_1v1", "greybox_1v1"):
        for a in FACS:
            for b in FACS:
                out.append((mp, a + "_vs_" + b))
    return out


def numbers(text):
    """Integers of 4 to 20 digits below 2^64 in the text."""
    return {int(x) for x in re.findall(r"\b[0-9]{4,20}\b", text) if int(x) < (1 << 64)}


def spent_numbers(root):
    """Spent numbers from the working tree and from each fetched branch; also returns which branches were found."""
    paths = ["rts/docs", "rts/tools", "rts/tests", "rts/data/scripts/ai_eval/ai_eval.json"]
    tree = subprocess.run(["git", "grep", "-nIiE", "seed", "--"] + paths, cwd=root, capture_output=True, text=True).stdout
    found = numbers(tree) | LISTED
    seen = []
    for branch in BRANCHES:
        ref = "origin/review/" + branch
        ok = subprocess.run(["git", "rev-parse", "--verify", "-q", ref], cwd=root, capture_output=True, text=True)
        if ok.returncode != 0:
            print("branch not found, not checked:", ref)
            continue
        text = subprocess.run(["git", "grep", "-nIiE", "seed", ref, "--"] + paths, cwd=root, capture_output=True, text=True).stdout
        found |= numbers(text)
        seen.append(branch)
    return sorted(found), seen


def main():
    root = sys.argv[1]
    candidates = [int(x) for x in sys.argv[2:]]
    # Verification of the derivation against the harness: base 20261213, prototype_1v1, skai_vs_water, game 0 (reports/ai_water_fixes/h2h/behaviour.jsonl).
    expected = 8831828278328383155
    got = game_seed(20261213, "prototype_1v1", "skai_vs_water", 0)
    print("verify GameSeed(20261213, prototype_1v1, skai_vs_water, 0) =", got, "expected", expected, "OK" if got == expected else "MISMATCH")
    if got != expected:
        sys.exit(2)
    bases, seen = spent_numbers(root)
    print("spent numbers", len(bases), "branches read", ",".join(seen))
    spent = [np.array(bases, dtype=np.uint64)]
    for mp, mu in cells():
        spent.append(vec_seeds(bases, mp, mu, 72))
    all_spent = np.unique(np.concatenate(spent))
    print("spent seeds", len(all_spent))
    base_set = set(bases)
    for c in candidates:
        derived = [game_seed(c, "prototype_1v1", mu, p) for mu in EVAL_CELLS for p in range(24)]
        # Games 0 to 71 of every cell, the wider check of the earlier reports.
        wide = [game_seed(c, mp, mu, g) for mp, mu in cells() for g in range(72)]
        hits = int(np.isin(np.array(derived, dtype=np.uint64), all_spent).sum())
        wide_hits = int(np.isin(np.array(wide, dtype=np.uint64), all_spent).sum())
        literal = int(np.isin(np.array(wide, dtype=np.uint64), np.array(bases, dtype=np.uint64)).sum())
        print(c, "itself spent:", c in base_set, "| evaluation derived seeds", len(derived), "distinct", len(set(derived)), "collisions", hits,
              "| all 72-game derived", len(wide), "distinct", len(set(wide)), "collisions", wide_hits, "literal collisions", literal)


main()
