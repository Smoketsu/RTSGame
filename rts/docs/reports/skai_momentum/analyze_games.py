# rts/docs/reports/skai_momentum/analyze_games.py
# Reads games/<variant>/<cell>_<n>/balance.jsonl (and the committed re-measure records as the shipped 72-game control) and
# prints per variant and cell: non-Skai wins of N with Wilson 95 % interval (slot 0 wins in skai_vs_skai), paired flips
# against shipped game by game (lost-to-won, won-to-lost, from the non-Skai side), median end tick, median army supply at
# 300 s per side (army_supply[1], slot-games still running), Roc Riders trained per Skai slot-game. Also checks that the
# shipped re-run equals the committed records (winner, end tick, state hash). Usage: python3 analyze_games.py <scratch dir> <repo>
import json, sys, os, math, statistics, glob
S, REPO = sys.argv[1], sys.argv[2]
RM = f'{REPO}/rts/docs/reports/remeasure_p009_p011'
CELLS = ['earth_vs_skai', 'fire_vs_skai', 'skai_vs_water', 'skai_vs_skai']
def recs(path):
    return {r['game']: r for r in (json.loads(l) for l in open(path)) if 'game' in r}
def wilson(k, n, z=1.96):
    if n == 0: return (0, 0)
    p = k / n; d = 1 + z * z / n; c = p + z * z / (2 * n); h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n))
    return ((c - h) / d * 100, (c + h) / d * 100)
def hero(cell):  # faction whose wins are counted
    a, b = cell.split('_vs_')
    return None if a == b else (a if b == 'skai' else b)
def won(r, cell):
    h = hero(cell)
    if h is None: return r['result'] == 'slot0'
    return r['result'] in ('slot0', 'slot1') and r[r['result']] == h
def side_sum(r, fac, key):
    out = []
    for s in (0, 1):
        if r[f'slot{s}'] == fac: out.append(r[f'summary{s}'])
    return out
def load_variant(v, cell):
    best = {}
    for p in sorted(glob.glob(f'{S}/games/{v}/{cell}_*/balance.jsonl')):
        best.update(recs(p))
    return best
control = {c: recs(f'{RM}/{c}/balance.jsonl') for c in CELLS}
print('## Shipped re-run against the committed re-measure records')
for c in CELLS:
    sh = load_variant('shipped', c)
    if not sh: continue
    same = sum(1 for g, r in sh.items() if control[c][g]['result'] == r['result'] and control[c][g]['end_tick'] == r['end_tick'] and control[c][g]['state_hash'] == r['state_hash'])
    print(f'{c}: {same} of {len(sh)} games identical (result, end tick, state hash)')
variants = sorted({os.path.basename(os.path.dirname(p)) for p in glob.glob(f'{S}/games/*/log_*')}, key=lambda v: ['shipped', 'D', 'D2', 'S', 'DS', 'D15', 'D1'].index(v) if v in ['shipped', 'D', 'D2', 'S', 'DS', 'D15', 'D1'] else 99)
print('\n## Cells (non-Skai wins; skai_vs_skai: slot 0 wins). Shipped = committed re-measure records on the same games.')
print('| Variant | Cell | Wins of N (Wilson 95 %) | Shipped on the same games | Flips lost-to-won / won-to-lost | Median end tick (shipped) | Army 300 s non-Skai / Skai (shipped) | Rocs trained per Skai slot-game (shipped) |')
for v in variants:
    for c in CELLS:
        rv = load_variant(v, c)
        if not rv: continue
        gs = sorted(rv); n = len(gs)
        base = [control[c][g] for g in gs]
        k = sum(won(rv[g], c) for g in gs); kb = sum(won(r, c) for r in base)
        up = sum(1 for g in gs if won(rv[g], c) and not won(control[c][g], c))
        down = sum(1 for g in gs if not won(rv[g], c) and won(control[c][g], c))
        lo, hi = wilson(k, n)
        def med_end(rs): return statistics.median(r['end_tick'] for r in rs)
        h = hero(c) or 'skai'
        def army(rs, fac, slot=None):
            vals = []
            for r in rs:
                for s in (0, 1):
                    if r[f'slot{s}'] == fac and (slot is None or s == slot):
                        a = r[f'summary{s}']['army_supply'][1]
                        if a is not None: vals.append(a)
            return statistics.median(vals) if vals else float('nan')
        def rocs(rs):
            vals = [r[f'summary{s}']['trained'].get('skai.roc_rider', 0) for r in rs for s in (0, 1) if r[f'slot{s}'] == 'skai']
            return sum(vals) / len(vals)
        if hero(c):
            a_txt = f'{army(rv.values(), h):g} / {army(rv.values(), "skai"):g} ({army(base, h):g} / {army(base, "skai"):g})'
        else:
            a_txt = f'{army(rv.values(), "skai", 0):g} / {army(rv.values(), "skai", 1):g} ({army(base, "skai", 0):g} / {army(base, "skai", 1):g})'
        print(f'| {v} | {c} | {k} of {n} ({lo:.1f} to {hi:.1f}) | {kb} | {up} / {down} | {med_end(rv.values()):g} ({med_end(base):g}) | {a_txt} | {rocs(rv.values()):.1f} ({rocs(base):.1f}) |')
