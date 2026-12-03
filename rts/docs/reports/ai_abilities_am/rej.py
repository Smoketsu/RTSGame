# rts/docs/reports/ai_abilities_am/rej.py
# Throwaway driver: re-plays every game of the cells with --trace (same seed derivation as --balance) and records the commands the simulation rejected, by reason and slot, plus the winner and end tick to check the replay equals the balance record. Usage from the repository root: python3 <this file> <report folder> <base seed> <scratch folder> <cell:games> ...  Output <report folder>/rejected_<cell>.jsonl
import json, subprocess, sys, re, os
from concurrent.futures import ThreadPoolExecutor
folder, seed, scratch = sys.argv[1:4]
cells = [c.split(':') for c in sys.argv[4:]]

def one(job):
    cell, g = job
    out = os.path.join(scratch, '%s_%d.trace' % (cell, g))
    subprocess.run(['dotnet', 'run', '--no-build', '-c', 'Release', '--project', 'rts/tools/BalanceHarness', '--', '--data', 'rts/data', '--trace', '--map', 'prototype_1v1', '--matchup', cell, '--seed', seed, '--game', str(g), '--profile-a', 'aggressive_s5', '--profile-b', 'aggressive_s5', '--max-game-seconds', '2400', '--out', out], capture_output=True)
    t = open(out).read().split('\n')
    rej = [l.split('=', 1)[1] for l in t if l.startswith('  commands rejected, whole game=')]
    outcome = [l for l in t if l.startswith('outcome:')]
    os.remove(out)
    return dict(cell=cell, game=g, rejected=rej, outcome=outcome[0] if outcome else None)

for cell, n in cells:
    jobs = [(cell, g) for g in range(int(n))]
    with ThreadPoolExecutor(4) as ex:
        res = list(ex.map(one, jobs))
    with open(os.path.join(folder, 'rejected_%s.jsonl' % cell), 'w') as f:
        for r in res:
            f.write(json.dumps(r) + '\n')
    print(cell, 'done', flush=True)
