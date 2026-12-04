# rts/docs/reports/earth_ai_ablation/extend_cache.py
# Throwaway: lets a 72-game --balance run reuse the games of a finished 24-game run of the same variant. The harness worker cache (RTS_WORKER_CACHE) is keyed by the SHA-256
# of the worker argument list, which includes "--games N"; a game's record does not depend on N (seed = GameSeed(base, map, matchup, g); checked: games 0-3 of a 4-game run equal
# games 0-3 of the 72-game A-M run byte for byte), so each cached file is copied under the key the larger run will ask for. Tool-side only; no record changes.
# Usage: python3 extend_cache.py <cache folder> <data folder as passed to --data> <cell> <from games> <to games>
import hashlib, os, shutil, sys

cache, data, cell, n_from, n_to = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5])

def key(games, g):
    # Same list and order as BalanceRunner (common) plus BehaviourRunner.PlayCells (chunk), RTS_CHUNK_GAMES=1, default max-game-seconds 2400.
    args = ['--data', data, '--seed', '20261207', '--max-game-seconds', '2400', '--games', str(games), '--profile', 'aggressive_s5', '--summary',
            '--map', 'prototype_1v1', '--matchup', cell, '--first', str(g), '--count', '1']
    return hashlib.sha256('\n'.join(args).encode()).hexdigest().upper() + '.jsonl'

copied = 0
for g in range(n_from):
    src = os.path.join(cache, key(n_from, g))
    if not os.path.exists(src):
        raise SystemExit('missing cache file for game %d: %s' % (g, src))
    shutil.copyfile(src, os.path.join(cache, key(n_to, g)))
    copied += 1
print('copied', copied)
