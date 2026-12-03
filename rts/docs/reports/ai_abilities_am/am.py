# rts/docs/reports/ai_abilities_am/am.py
# Throwaway analysis of the A-M cells (ai_earth_abilities.md A-M): per-cell Earth ability use, composition, use checks U-1 to U-5, results. Run from this folder: python3 am.py > am_out.txt
import json, math, statistics as st
from collections import Counter

def wilson(w, n, z=1.96):
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return round(100 * (c - h), 1), round(100 * (c + h), 1)

def load(cell):
    return [g for g in (json.loads(l) for l in open(cell + '/balance.jsonl')) if 'matchup' in g]

cells = ['earth_vs_skai', 'earth_vs_water', 'earth_vs_earth']
data = {}
for cell in cells:
    games = load(cell)
    slots = [(g, s) for g in games for s in (0, 1) if g['slot%d' % s] == 'earth']
    n = len(games)
    print('==', cell, n, 'games,', len(slots), 'Earth slots')
    rows = []
    for g, s in slots:
        e = g['summary%d' % s]
        rows.append(dict(game=g['game'], slot=s, opening=g['opening%d' % s], won=g['result'] == 'slot%d' % s,
                         raise_=e['mechanics'].get('raise_ground', 0), recast=e['mechanics'].get('recast', 0), ground=e['mechanics'].get('downdraft', 0),
                         guard=e['trained'].get('earth.guardian', 0), siege=e['trained'].get('earth.siege_beast', 0),
                         shaping=e['completed'].get('earth.shaping_structure', 0), vault=e['completed'].get('earth.resonance_vault', 0), spire=e['completed'].get('earth.gravity_spire', 0),
                         lancer=e['trained'].get('earth.lancer', 0), sentinel=e['trained'].get('earth.sentinel', 0), bruiser=e['trained'].get('earth.bruiser', 0),
                         wl=e['worker_losses'], wlp=e['worker_losses_pre_overrun'], army=e['army_supply']))
    data[cell] = rows
    m = lambda k: round(st.mean(r[k] for r in rows), 2)
    print('openings', dict(Counter(r['opening'] for r in rows)))
    for k in ('raise_', 'recast', 'ground', 'guard', 'siege', 'shaping', 'vault', 'spire', 'wl', 'wlp'):
        print('  %-8s mean/game %6.2f  games>0 %d' % (k, m(k), sum(1 for r in rows if r[k] > 0)))
    comb = sum(r['bruiser'] + r['lancer'] + r['sentinel'] + r['guard'] + r['siege'] for r in rows)
    print('  lancer share %.3f sentinel share %.3f guardian share %.3f' % (sum(r['lancer'] for r in rows) / comb, sum(r['sentinel'] for r in rows) / comb, sum(r['guard'] for r in rows) / comb))
    print('  median end tick', st.median(g['end_tick'] for g in games))
    print('  median wl', st.median(r['wl'] for r in rows), 'wlp', st.median(r['wlp'] for r in rows), 'army 180/300/450', [st.median([r['army'][i] for r in rows if r['army'][i] is not None] or [-1]) for i in range(3)])
    if cell != 'earth_vs_earth':
        w = sum(r['won'] for r in rows); print('  Earth wins', w, 'of', n, 'Wilson', wilson(w, n))
    else:
        w = sum(1 for g in games if g['result'] == 'slot0'); print('  slot0 wins', w, 'of', n, 'Wilson', wilson(w, n))
    for o in sorted({r['opening'] for r in rows}):
        sub = [r for r in rows if r['opening'] == o]
        print('  opening %-20s n=%2d wins=%2d raise>0=%2d guardian>0=%2d siege>0=%2d recast>0=%2d grounding>0=%2d wl mean %.1f' % (o, len(sub), sum(r['won'] for r in sub), sum(r['raise_'] > 0 for r in sub), sum(r['guard'] > 0 for r in sub), sum(r['siege'] > 0 for r in sub), sum(r['recast'] > 0 for r in sub), sum(r['ground'] > 0 for r in sub), st.mean(r['wl'] for r in sub)))
print('== USE CHECKS')
for c in ('earth_vs_skai', 'earth_vs_water'):
    n = sum(1 for r in data[c] if r['raise_'] > 0); print('U-1', c, n, 'of 72 (need 60)', 'PASS' if n >= 60 else 'FAIL')
for c in ('earth_vs_skai', 'earth_vs_water'):
    n = sum(1 for r in data[c] if r['guard'] > 0); print('U-2', c, n, 'of 72 (need 60)', 'PASS' if n >= 60 else 'FAIL')
a = sum(1 for r in data['earth_vs_skai'] if r['recast'] > 0)
b = sum(r['recast'] for r in data['earth_vs_water']); c = sum(r['recast'] for r in data['earth_vs_earth'])
print('U-3 skai recast games', a, '(need 36); water recasts', b, 'earth recasts', c, 'PASS' if a >= 36 and b == 0 and c == 0 else 'FAIL')
sp = [r for r in data['earth_vs_skai'] if r['spire'] > 0]; gc = sum(1 for r in sp if r['ground'] > 0)
print('U-4 spire games', len(sp), 'with grounding', gc, 'share', round(gc / len(sp), 3) if sp else None, 'PASS' if sp and gc / len(sp) >= 0.75 else 'FAIL')
tot = pk = 0
for c in cells:
    for r in data[c]:
        if r['opening'] == 'earth_siege':
            tot += 1; pk += r['siege'] > 0
print('U-5 earth_siege drawn (all cells)', tot, 'with siege beast', pk, 'PASS' if tot and pk * 2 >= tot else 'FAIL')
for c in cells:
    t = sum(1 for r in data[c] if r['opening'] == 'earth_siege'); p = sum(1 for r in data[c] if r['opening'] == 'earth_siege' and r['siege'] > 0)
    print('   U-5 by cell', c, t, p)
print('== REJECTED COMMANDS (from rej.py traces; Earth slots only; mirror counts both slots)')
import os
for cell in cells:
    p = 'rejected_%s.jsonl' % cell
    if not os.path.exists(p):
        print(cell, 'not traced'); continue
    byslot = {g['game']: g for g in load(cell)}
    c = Counter(); n = 0; withrej = 0
    for l in open(p):
        r = json.loads(l); g = byslot[r['game']]; n += 1; any_ = False
        for slot, txt in enumerate(r['rejected']):
            if g['slot%d' % slot] != 'earth' or txt.strip() in ('-', ''):
                continue
            any_ = True
            for part in txt.split(','):
                k, _, v = part.strip().rpartition(':'); c[k] += int(v)
        withrej += any_
    print(cell, 'games traced', n, 'games with an Earth rejection', withrej, 'by reason', dict(c), 'per Earth slot-game %.3f' % (sum(c.values()) / (n * (2 if cell == 'earth_vs_earth' else 1))))
