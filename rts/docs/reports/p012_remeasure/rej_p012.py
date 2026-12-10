# rts/docs/reports/p012_remeasure/rej_p012.py
# Throwaway driver (reduced from remeasure_p009_p011/rej2.py): re-plays every game of one cell with --trace (same seed derivation as --balance) and records per game the winner line and the commands the simulation rejected, by reason and slot, taken from the trace line "commands rejected, whole game=". Usage from the repository root: python3 <this file> <data folder> <base seed> <scratch folder> <output jsonl> <cell:games>. Output: one JSON object per game.
import json, subprocess, sys, os
from concurrent.futures import ThreadPoolExecutor

# Command-line arguments. data: folder given to --data; seed: base seed (decimal ulong); scratch: folder for temporary traces; outp: output file path; cell/n: matchup id and game count (1..72).
data, seed, scratch, outp, cellspec = sys.argv[1:6]
cell, n = cellspec.split(':')

def one(g):
    """Plays game g of the cell with a trace; returns {game, rejected, outcome}. g: game index 0..n-1."""
    out = os.path.join(scratch, '%s_%d.trace' % (cell, g))
    subprocess.run(['dotnet', 'run', '--no-build', '-c', 'Release', '--project', 'rts/tools/BalanceHarness', '--', '--data', data, '--trace', '--map', 'prototype_1v1', '--matchup', cell, '--seed', seed, '--game', str(g), '--profile-a', 'aggressive_s5', '--profile-b', 'aggressive_s5', '--max-game-seconds', '2400', '--out', out], capture_output=True)
    # Trace lines of the finished game.
    t = open(out).read().split('\n')
    os.remove(out)
    return dict(game=g,
                rejected=[l.split('=', 1)[1] for l in t if l.startswith('  commands rejected, whole game=')],
                outcome=[l for l in t if l.startswith('outcome:')])

with ThreadPoolExecutor(4) as ex:
    res = list(ex.map(one, range(int(n))))
with open(outp, 'w') as f:
    for r in res:
        f.write(json.dumps(r) + '\n')
