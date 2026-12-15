# rts/docs/reports/water_strength_2/seedcheck/check_p013_seeds.py
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
# Seed freshness check for the P-013 re-measure: derived seeds of every cell of the run under candidate base seeds against the derived seeds
# of every spent base seed (numbers found in the repository text, every remote branch, plus the coordinator's list) in every cell of every map.
import sys, re, subprocess
import numpy as np
sys.path.insert(0, sys.path[0])
from seedlib import *
root = sys.argv[1]
extra = {7105284639182, 8836402715593, 3951846027715, 6083519274027, 4417268905531, 5290317746113, 9317408256421, 7701042219, 20261128, 20261219, 20261223}
bases = set(spent_bases(root)) | extra
# numbers from every remote branch: git grep seed lines
refs = subprocess.run("git for-each-ref --format='%(refname)' refs/remotes/origin", shell=True, capture_output=True, text=True, cwd=root).stdout.split()
for r in refs:
    out = subprocess.run(["git", "grep", "-hiIE", "seed", r, "--", "rts/docs", "rts/tools", "rts/tests", "rts/data"], capture_output=True, text=True, cwd=root).stdout
    for x in re.findall(r"\b[0-9]{4,20}\b", out):
        if int(x) < (1 << 64): bases.add(int(x))
bases = sorted(bases)
print("spent numbers", len(bases))
spent = [np.array(bases, dtype=np.uint64)]
for mp, mu in cells():
    spent.append(vec_seeds(bases, mp, mu, 256))
allspent = np.unique(np.concatenate(spent))
RUN = [("fire_vs_water", 72), ("earth_vs_water", 72), ("skai_vs_water", 72), ("water_vs_water", 24), ("fire_vs_skai", 24), ("earth_vs_skai", 24),
       ("earth_vs_fire", 24), ("fire_vs_fire", 24), ("earth_vs_earth", 24), ("skai_vs_skai", 24)]
barr = np.array(bases, dtype=np.uint64)
def hits_of(c):
    d = np.array([game_seed(c, "prototype_1v1", mu, g) for mu, n in RUN for g in range(n)], dtype=np.uint64)
    n = int(np.isin(barr, d).sum())  # candidate derived seed equal to a spent base number
    for mp, mu in cells():
        n += int(np.isin(vec_seeds(bases, mp, mu, 256), d).sum())
    return n, len(d), len(set(d.tolist()))
for c in [int(x) for x in sys.argv[2:]]:
    n, tot, dist = hits_of(c)
    print(c, "is itself spent:", c in set(bases), "derived", tot, "distinct", dist, "collisions", n)
# positive control: the spent base 9317408256421 must collide with itself
print("control (spent 9317408256421):", hits_of(9317408256421))
