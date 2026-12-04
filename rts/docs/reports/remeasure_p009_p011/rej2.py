# rts/docs/reports/remeasure_p009_p011/rej2.py
# Throwaway driver (extends ai_abilities_am/rej.py): re-plays every game of a cell with --trace (same seed derivation as --balance) and records per game: the commands the simulation rejected (by reason and slot), the winner and end tick (to check the replay equals the balance record), the standing and lost static defences per slot up to t=300 s, and the units lost per slot over the whole game. Usage from the repository root: python3 <this file> <report folder> <base seed> <scratch folder> <cell:games> ... Output <report folder>/rejected_<cell>.jsonl
import json, subprocess, sys, re, os
from concurrent.futures import ThreadPoolExecutor
folder, seed, scratch = sys.argv[1:4]
cells = [c.split(':') for c in sys.argv[4:]]
TOWERS = ('skai.perch_tower', 'fire.brazier', 'water.coral_turret', 'earth.gravity_spire')

def counts(txt):
    # Parses 'a:1,b:2' into a dict; '-' is empty.
    d = {}
    if txt in ('-', ''):
        return d
    for p in txt.split(','):
        k, _, v = p.rpartition(':'); d[k] = int(v)
    return d

def one(job):
    cell, g = job
    out = os.path.join(scratch, '%s_%d.trace' % (cell, g))
    subprocess.run(['dotnet', 'run', '--no-build', '-c', 'Release', '--project', 'rts/tools/BalanceHarness', '--', '--data', 'rts/data', '--trace', '--map', 'prototype_1v1', '--matchup', cell, '--seed', seed, '--game', str(g), '--profile-a', 'aggressive_s5', '--profile-b', 'aggressive_s5', '--max-game-seconds', '2400', '--out', out], capture_output=True)
    t = open(out).read().split('\n')
    rej = [l.split('=', 1)[1] for l in t if l.startswith('  commands rejected, whole game=')]
    outcome = [l for l in t if l.startswith('outcome:')]
    # towers: standing at the last sample at or before 300 s, plus cumulative lost up to then, per slot
    stand = [None, None]; lost300 = [0, 0]; lost_all = [{}, {}]; sample_t = [None, None]
    for l in t:
        m = re.match(r't=(\d+)s P([01]) \S+ ', l)
        if not m:
            continue
        sec, slot = int(m.group(1)), int(m.group(2))
        done = counts(re.search(r' done=(\S+)', l).group(1)); lost = counts(re.search(r' lost=(\S+)', l).group(1))
        for k, v in lost.items():
            lost_all[slot][k] = lost_all[slot].get(k, 0) + v
        if sec <= 300:
            stand[slot] = sum(done.get(k, 0) for k in TOWERS); sample_t[slot] = sec
            lost300[slot] += sum(lost.get(k, 0) for k in TOWERS)
    os.remove(out)
    return dict(cell=cell, game=g, rejected=rej, outcome=outcome[0] if outcome else None, towers_standing_300=stand, towers_lost_by_300=lost300, last_sample_s=sample_t, lost_units=lost_all)

for cell, n in cells:
    jobs = [(cell, g) for g in range(int(n))]
    with ThreadPoolExecutor(4) as ex:
        res = list(ex.map(one, jobs))
    with open(os.path.join(folder, 'rejected_%s.jsonl' % cell), 'w') as f:
        for r in res:
            f.write(json.dumps(r) + '\n')
    print(cell, 'done', flush=True)
