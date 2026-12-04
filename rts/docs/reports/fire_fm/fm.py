# rts/docs/reports/fire_fm/fm.py
# Throwaway analysis of the Fire AI cells (fire_faction.md F-M): bars FB-7 to FB-11 on fire_vs_skai and fire_vs_water, information for earth_vs_fire and fire_vs_fire. Run from this folder: python3 fm.py > fm_out.txt
import json, math, os, statistics as st
from collections import Counter
AIR = ('fire.ember_slinger', 'fire.skyburner')  # Fire combat units whose weapon can_target includes air (rts/data/units/fire)
COMBAT = ('fire.ember_slinger', 'fire.slagfist', 'fire.skyburner', 'fire.magma_mortar', 'fire.pyroclast')

def wilson(w, n, z=1.96):
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return round(100 * (c - h), 1), round(100 * (c + h), 1)

def rejected(cell):
    p = 'rejected_%s.jsonl' % cell
    if not os.path.exists(p):
        return None
    c = Counter(); games = 0
    for l in open(p):
        r = json.loads(l)
        games += 1
        for slot, txt in enumerate(r['rejected']):
            if txt.strip() in ('-', ''):
                continue
            for part in txt.split(','):
                k, _, n = part.strip().rpartition(':')
                c[(slot, k)] += int(n)
    return games, c

res = {}
for cell in ('fire_vs_skai', 'fire_vs_water', 'earth_vs_fire', 'fire_vs_fire'):
    if not os.path.exists(cell + '/balance.jsonl'):
        print('==', cell, 'NOT RUN'); continue
    games = [g for g in (json.loads(l) for l in open(cell + '/balance.jsonl')) if 'matchup' in g]
    n = len(games)
    slots = [(g, s) for g in games for s in (0, 1) if g['slot%d' % s] == 'fire']
    rows = []
    for g, s in slots:
        e = g['summary%d' % s]
        tr = {u: e['trained'].get(u, 0) for u in COMBAT}
        tot = sum(tr.values())
        rows.append(dict(op=g['opening%d' % s], won=g['result'] == 'slot%d' % s, bo=e['mechanics'].get('burnout', 0), aa=sum(tr[u] for u in AIR), tot=tot, tr=tr,
                         wl=e['worker_losses'], wlp=e['worker_losses_pre_overrun'], army=e['army_supply'], cald=e['completed'].get('fire.brazier', 0)))
    print('==', cell, n, 'games,', len(rows), 'Fire slots')
    print('openings (Fire slots)', dict(Counter(r['op'] for r in rows)))
    if cell != 'fire_vs_fire':
        w = sum(r['won'] for r in rows); print('Fire wins', w, 'of', n, 'Wilson', wilson(w, n))
    else:
        w = sum(1 for g in games if g['result'] == 'slot0'); print('slot0 wins', w, 'of', n, 'Wilson', wilson(w, n))
    print('median end tick', st.median(g['end_tick'] for g in games), 'distinct play signatures', len({g['play_signature'] for g in games}), 'of', n)
    T = sum(r['tot'] for r in rows); A = sum(r['aa'] for r in rows)
    print('anti-air share summed %.3f ; games with share >= 0.25: %d of %d' % (A / T, sum(1 for r in rows if r['tot'] and r['aa'] / r['tot'] >= 0.25), len(rows)))
    print('trained share by unit', {u: round(sum(r['tr'][u] for r in rows) / T, 3) for u in COMBAT}, 'mean per slot-game', {u.split('.')[1]: round(st.mean(r['tr'][u] for r in rows), 1) for u in COMBAT})
    bo = [r['bo'] for r in rows]
    print('burnout casts per slot-game: mean %.2f median %s min %d max %d; slot-games with >=1: %d of %d (%.3f)' % (st.mean(bo), st.median(bo), min(bo), max(bo), sum(1 for b in bo if b > 0), len(bo), sum(1 for b in bo if b > 0) / len(bo)))
    print('slot-games with >= 3 casts', sum(1 for b in bo if b >= 3))
    print('Fire worker_losses median', st.median(r['wl'] for r in rows), 'mean %.1f' % st.mean(r['wl'] for r in rows), 'pre_overrun median', st.median(r['wlp'] for r in rows), 'mean %.1f' % st.mean(r['wlp'] for r in rows))
    print('Fire army_supply 180/300/450 medians', [st.median([r['army'][i] for r in rows if r['army'][i] is not None] or [-1]) for i in range(3)])
    for o in sorted({r['op'] for r in rows}):
        sub = [r for r in rows if r['op'] == o]
        print('  opening %-22s n=%2d wins=%2d aa_share %.3f burnout mean %.1f wl mean %.1f' % (o, len(sub), sum(r['won'] for r in sub), sum(r['aa'] for r in sub) / max(1, sum(r['tot'] for r in sub)), st.mean(r['bo'] for r in sub), st.mean(r['wl'] for r in sub)))
    rj = rejected(cell)
    print('rejected commands by (slot, reason) over', rj[0] if rj else 0, 'traced games:', dict(rj[1]) if rj else 'not traced')
    res[cell] = (rows, games)
print('== BARS')
for c in ('fire_vs_skai', 'fire_vs_water'):
    if c not in res: continue
    rows, games = res[c]
    T = sum(r['tot'] for r in rows); A = sum(r['aa'] for r in rows)
    if c == 'fire_vs_skai':
        s60 = sum(1 for r in rows if r['tot'] and r['aa'] / r['tot'] >= 0.25)
        print('FB-7', 'share %.3f (>=0.35) and games>=0.25: %d (>=60)' % (A / T, s60), 'PASS' if A / T >= 0.35 and s60 >= 60 else 'FAIL')
        m1, m2 = st.median(r['wl'] for r in rows), st.median(r['wlp'] for r in rows)
        print('FB-8 median worker_losses', m1, '(<=16) pre_overrun', m2, '(<=4)', 'PASS' if m1 <= 16 and m2 <= 4 else 'FAIL')
    w = sum(r['won'] for r in rows)
    print('FB-9', c, 'Fire wins', w, '(12..60)', 'PASS' if 12 <= w <= 60 else 'FAIL')
    oc = Counter(r['op'] for r in rows); sig = len({g['play_signature'] for g in games}) / len(games)
    print('FB-10', c, dict(oc), '(each >=10)', 'signature share %.3f (>=0.9)' % sig, 'PASS' if len(oc) == 3 and min(oc.values()) >= 10 and sig >= 0.9 else 'FAIL')
    bo = [r['bo'] for r in rows]
    use = sum(1 for b in bo if b > 0) / len(bo)
    print('FB-11', c, 'use share %.3f (>=0.9)' % use, 'median casts', st.median(bo), '(>=3)', '(insufficient_health rejection: see rejected line above)')
