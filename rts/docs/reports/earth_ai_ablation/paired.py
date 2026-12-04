# rts/docs/reports/earth_ai_ablation/paired.py
# Throwaway: paired comparison of two balance.jsonl files that played the same game seeds (Earth slot): win transitions, by the opening drawn in the second file, and the sign test count.
# --xor2 maps game g of the second file to game g^2 of the first: base seed 20261205 and 20261207 differ only in bit 1 and SeedDerivation.GameSeed XORs the base seed with the game
# index, so game g at 20261207 is game g^2 at 20261205 (same seed, checked on all 72 records).
# Usage: python3 paired.py [--xor2] <before.jsonl> <after.jsonl> [games]
import json, sys
from collections import Counter

args = sys.argv[1:]
xor = 0
if args[0] == '--xor2':
    xor = 2; args = args[1:]
load = lambda p: {x['game']: x for x in (json.loads(l) for l in open(p)) if 'game' in x}
before, after = load(args[0]), load(args[1])
n = int(args[2]) if len(args) > 2 else len(after)
slot = lambda x: 0 if x['slot0'] == 'earth' else 1
won = lambda x: x['result'] == 'slot%d' % slot(x)
same_seed = sum(before[g ^ xor]['seed'] == after[g]['seed'] for g in range(n))
c = Counter()
for g in range(n):
    c[(after[g].get('opening%d' % slot(after[g]), '-'), won(before[g ^ xor]), won(after[g]))] += 1
print('games', n, 'same seed', same_seed, 'wins before', sum(won(before[g ^ xor]) for g in range(n)), 'after', sum(won(after[g]) for g in range(n)))
print('won->lost', sum(v for k, v in c.items() if k[1] and not k[2]), 'lost->won', sum(v for k, v in c.items() if not k[1] and k[2]))
for k, v in sorted(c.items()):
    print('  opening %-20s before %-5s after %-5s %d' % (k[0], k[1], k[2], v))
