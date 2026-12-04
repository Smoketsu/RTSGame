# rts/docs/reports/remeasure_p009_p011/analyze.py
# Throwaway analysis of the P-009 / P-011 re-measure cells: per-cell tables for each side, with the previous measurement of the same cell (computed by the same code from the older report's balance.jsonl), and the bars P-009 section 9, P-011 R-1 to R-7 and fire_faction.md FB-7 to FB-11. Run from this folder: python3 analyze.py > analysis_out.txt. Cells without a balance.jsonl are skipped; rejected_<cell>.jsonl (rej2.py) adds rejections, towers at 300 s and Roc losses.
import json, math, os, statistics as st
from collections import Counter

R = '..'  # reports folder
PREV = {  # cell -> (label, balance.jsonl of the previous measurement of the same cell, its base seed)
    'earth_vs_skai': ('ai_abilities_am', R + '/ai_abilities_am/earth_vs_skai/balance.jsonl'),
    'earth_vs_water': ('ai_abilities_am', R + '/ai_abilities_am/earth_vs_water/balance.jsonl'),
    'earth_vs_earth': ('ai_abilities_am', R + '/ai_abilities_am/earth_vs_earth/balance.jsonl'),
    'fire_vs_skai': ('fire_fm', R + '/fire_fm/fire_vs_skai/balance.jsonl'),
    'fire_vs_water': ('fire_fm', R + '/fire_fm/fire_vs_water/balance.jsonl'),
    'earth_vs_fire': ('fire_fm', R + '/fire_fm/earth_vs_fire/balance.jsonl'),
    'fire_vs_fire': ('fire_fm', R + '/fire_fm/fire_vs_fire/balance.jsonl'),
    'skai_vs_skai': ('roster_numbers_2/mirrors_after', R + '/roster_numbers_2/mirrors_after/balance.jsonl'),
    'water_vs_water': ('roster_numbers_2/mirrors_after', R + '/roster_numbers_2/mirrors_after/balance.jsonl'),
    'skai_vs_water': ('ai_water_fixes/self_s5', R + '/ai_water_fixes/self_s5/balance.jsonl'),
}
CELLS = ['earth_vs_skai', 'fire_vs_skai', 'skai_vs_water', 'earth_vs_water', 'fire_vs_water', 'earth_vs_fire', 'earth_vs_earth', 'fire_vs_fire', 'skai_vs_skai', 'water_vs_water']
AIR = ('fire.ember_slinger', 'fire.skyburner')
FCOMBAT = ('fire.ember_slinger', 'fire.slagfist', 'fire.skyburner', 'fire.magma_mortar', 'fire.pyroclast')

def wilson(w, n, z=1.96):
    if n == 0:
        return (0, 0)
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return (round(100 * (c - h), 1), round(100 * (c + h), 1))

def med(xs):
    xs = [x for x in xs if x is not None]
    return st.median(xs) if xs else None

def mean(xs):
    xs = [x for x in xs if x is not None]
    return round(st.mean(xs), 2) if xs else None

def load(path, cell=None):
    return [g for g in (json.loads(l) for l in open(path)) if 'matchup' in g and (cell is None or g['matchup'] == cell)]

def load_rej(cell, folder='.'):
    p = '%s/rejected_%s.jsonl' % (folder, cell)
    if not os.path.exists(p):
        return None
    return {r['game']: r for r in (json.loads(l) for l in open(p))}

def reasons(txt):
    c = Counter()
    if txt.strip() in ('-', ''):
        return c
    for part in txt.split(','):
        k, _, v = part.strip().rpartition(':'); c[k] += int(v)
    return c

def metrics(cell, games, rej):
    """Per-cell dict. sides: faction names (cross cell) or slot0/slot1 (mirror)."""
    f0, f1 = cell.split('_vs_')
    mirror = f0 == f1
    out = dict(cell=cell, n=len(games))
    decided = [g for g in games if g['result'] in ('slot0', 'slot1')]
    out['undecided'] = len(games) - len(decided)
    out['median_end_tick'] = med([g['end_tick'] for g in games])
    # wins of the first-named faction (cross) or slot 0 (mirror)
    if mirror:
        w = sum(1 for g in games if g['result'] == 'slot0')
    else:
        w = sum(1 for g in games if g['result'] == 'slot%d' % (0 if g['slot0'] == f0 else 1))
    out['wins'] = w; out['wilson'] = wilson(w, len(games)); out['wins_label'] = 'slot 0' if mirror else f0
    # sides
    sides = {}
    keys = ['slot0', 'slot1'] if mirror else [f0, f1]
    for k in keys:
        rows = []
        for g in games:
            for s in (0, 1):
                name = 'slot%d' % s if mirror else g['slot%d' % s]
                if name != k:
                    continue
                e = g['summary%d' % s]; r = rej.get(g['game']) if rej else None
                mech = e['mechanics']; tr = e['trained']; comp = e['completed']
                combat = sum(v for u, v in tr.items() if u in FCOMBAT)
                row = dict(game=g['game'], slot=s, won=g['result'] == 'slot%d' % s, opening=g.get('opening%d' % s, '-'), army=e['army_supply'],
                           wl=e['worker_losses'], wlp=e['worker_losses_pre_overrun'], prod=e['producers'][1] if e.get('producers') else None,
                           roc=tr.get('skai.roc_rider', 0), guard=tr.get('earth.guardian', 0), raise_=mech.get('raise_ground', 0), recast=mech.get('recast', 0),
                           ground=mech.get('downdraft', 0), spire=comp.get('earth.gravity_spire', 0), burnout=mech.get('burnout', 0),
                           air=sum(tr.get(u, 0) for u in AIR), fcombat=combat, siege=tr.get('earth.siege_beast', 0), end=g['end_tick'])
                if r and 'towers_standing_300' in r:
                    row['towers300'] = r['towers_standing_300'][s] + r['towers_lost_by_300'][s] if r['towers_standing_300'][s] is not None else None
                    row['roc_lost'] = r['lost_units'][s].get('skai.roc_rider', 0)
                if r:
                    row['rej'] = reasons(r['rejected'][s]) if len(r['rejected']) > s else Counter()
                rows.append(row)
        sides[k] = rows
    out['sides'] = sides
    return out

def fmt(x):
    return '-' if x is None else x

def show(m, label):
    print('---- %s: %s (%d games)' % (m['cell'], label, m['n']))
    print('  %s wins %d of %d (Wilson %s to %s); undecided %d; median end tick %s' % (m['wins_label'], m['wins'], m['n'], m['wilson'][0], m['wilson'][1], m['undecided'], m['median_end_tick']))
    for k, rows in m['sides'].items():
        pre = '  [%s]' % k
        print(pre, 'slot-games', len(rows), '| army 300 s / 450 s median', med([r['army'][1] for r in rows]), '/', med([r['army'][2] for r in rows]),
              '| workers lost median', med([r['wl'] for r in rows]), '(pre-overrun', med([r['wlp'] for r in rows]), ')')
        if any('towers300' in r for r in rows):
            t = [r.get('towers300') for r in rows]
            print(pre, 'towers built by 300 s: mean', mean(t), 'median', med(t), 'games with 0:', sum(1 for x in t if x == 0), 'of', len([x for x in t if x is not None]))
        if k == 'skai' or m['cell'].startswith('skai_vs_skai'):
            print(pre, 'Roc Riders trained mean', mean([r['roc'] for r in rows]), 'total', sum(r['roc'] for r in rows),
                  '| lost mean', mean([r.get('roc_lost') for r in rows]), 'total', sum(r.get('roc_lost', 0) for r in rows) if 'roc_lost' in rows[0] else '-')
        if k == 'earth' or m['cell'] == 'earth_vs_earth':
            print(pre, 'Guardians trained mean', mean([r['guard'] for r in rows]), 'games>0', sum(r['guard'] > 0 for r in rows), '| raise_ground mean', mean([r['raise_'] for r in rows]), 'games>0', sum(r['raise_'] > 0 for r in rows),
                  '| recast mean', mean([r['recast'] for r in rows]), 'games>0', sum(r['recast'] > 0 for r in rows), '| grounding mean', mean([r['ground'] for r in rows]), 'games>0', sum(r['ground'] > 0 for r in rows),
                  '| Forge Rings 300 s mean', mean([r['prod'] for r in rows]))
        if k == 'fire' or m['cell'] == 'fire_vs_fire':
            tot = sum(r['fcombat'] for r in rows)
            print(pre, 'Burnout casts mean', mean([r['burnout'] for r in rows]), 'median', med([r['burnout'] for r in rows]), 'min', min(r['burnout'] for r in rows), '| anti-air share (Slinger+Skyburner)', round(sum(r['air'] for r in rows) / tot, 3) if tot else None)
        if k in ('earth', 'fire') or m['cell'] in ('earth_vs_earth', 'fire_vs_fire'):
            ops = Counter(r['opening'] for r in rows); wins = Counter(r['opening'] for r in rows if r['won'])
            print(pre, 'openings drawn (wins):', ', '.join('%s %d (%d)' % (o, ops[o], wins[o]) for o in sorted(ops)))
        if any('rej' in r for r in rows):
            c = Counter()
            for r in rows:
                c.update(r.get('rej', {}))
            print(pre, 'rejected by reason', dict(c), 'games with any', sum(1 for r in rows if r.get('rej')))

def main():
    ms = {}; prev = {}
    for cell in CELLS:
        if not os.path.exists(cell + '/balance.jsonl'):
            print('== %s: not run' % cell); continue
        m = metrics(cell, load(cell + '/balance.jsonl'), load_rej(cell)); ms[cell] = m
        print('=' * 8, cell)
        show(m, 'NOW (seed 7701042219)')
        if cell in PREV and os.path.exists(PREV[cell][1]):
            pm = metrics(cell, load(PREV[cell][1], cell), load_rej(cell, os.path.dirname(os.path.dirname(PREV[cell][1])) if PREV[cell][0] in ('ai_abilities_am', 'fire_fm') else '/nonexistent'))
            prev[cell] = pm
            show(pm, 'PREVIOUS (%s)' % PREV[cell][0])
    # ---------------- bars
    print('\n' + '=' * 8, 'BARS')
    def side(cell, k):
        return ms[cell]['sides'][k] if cell in ms else None
    # P-011
    if 'earth_vs_water' in ms:
        ew = ms['earth_vs_water']; er = side('earth_vs_water', 'earth')
        print('R-1 Earth wins vs Water', ew['wins'], 'of', ew['n'], '(>=47)', 'PASS' if ew['wins'] >= 47 else 'FAIL')
        a = med([r['army'][2] for r in er]); print('R-2 Earth army supply 450 s median vs Water', a, '(>=53)', 'PASS' if a is not None and a >= 53 else 'FAIL')
        p = mean([r['prod'] for r in er]); print('R-3 Forge Rings at 300 s mean vs Water', p, '(>=4.8)', 'PASS' if p is not None and p >= 4.8 else 'FAIL')
        n4 = sum(r['raise_'] > 0 for r in er); print('R-4 raise_ground in games', n4, 'of', ew['n'], '(>=56)', 'PASS' if n4 >= 56 else 'FAIL')
    if 'earth_vs_skai' in ms:
        es = side('earth_vs_skai', 'earth'); a = med([r['army'][1] for r in es])
        print('R-5 Earth army supply 300 s median vs Skai', a, '(>=12)', 'PASS' if a is not None and a >= 12 else 'FAIL')
        rc = sum(r['recast'] > 0 for r in es)
        sp = [r for r in es if r['spire'] > 0]; gc = sum(r['ground'] > 0 for r in sp)
        wr = sum(r['recast'] for r in side('earth_vs_water', 'earth')) if 'earth_vs_water' in ms else None
        mr = sum(r['recast'] for rows in ms['earth_vs_earth']['sides'].values() for r in rows) if 'earth_vs_earth' in ms else None
        print('R-7/U-3 recast games vs Skai', rc, '(>=36); recasts vs Water', wr, 'and in mirror', mr, '(both 0)')
        print('R-7/U-4 Spire completed games', len(sp), 'grounding in', gc, 'share', round(gc / len(sp), 3) if sp else None, '(>=0.75)', 'PASS' if sp and gc / len(sp) >= 0.75 else 'FAIL')
    if 'earth_vs_earth' in ms:
        w = ms['earth_vs_earth']['wins']; print('R-6 mirror slot 0 wins', w, 'of', ms['earth_vs_earth']['n'], '(7 to 17)', 'PASS' if 7 <= w <= 17 else 'FAIL')
    # FB
    if 'fire_vs_skai' in ms:
        fr = side('fire_vs_skai', 'fire'); tot = sum(r['fcombat'] for r in fr); air = sum(r['air'] for r in fr)
        ok60 = sum(1 for r in fr if r['fcombat'] and r['air'] / r['fcombat'] >= 0.25)
        print('FB-7 anti-air share summed', round(air / tot, 3), '(>=0.35); games with share >=0.25:', ok60, 'of', len(fr), '(>=60)', 'PASS' if air / tot >= 0.35 and ok60 >= 60 else 'FAIL')
        wl = med([r['wl'] for r in fr]); wlp = med([r['wlp'] for r in fr])
        print('FB-8 Fire workers lost median', wl, '(<=16), pre-overrun median', wlp, '(<=4)', 'PASS' if wl <= 16 and wlp <= 4 else 'FAIL')
    fw = {c: ms[c]['wins'] for c in ('fire_vs_skai', 'fire_vs_water') if c in ms}
    if fw:
        print('FB-9 Fire wins', fw, '(each 12 to 60)', 'PASS' if all(12 <= v <= 60 for v in fw.values()) and len(fw) == 2 else 'FAIL')
    for c in ('fire_vs_skai', 'fire_vs_water'):
        if c not in ms:
            continue
        fr = side(c, 'fire'); ops = Counter(r['opening'] for r in fr)
        sig = len({g['play_signature'] for g in load(c + '/balance.jsonl')}) / ms[c]['n']
        print('FB-10', c, 'openings', dict(ops), '(each >=10)', 'distinct signatures share', round(sig, 3), '(>=0.9)', 'PASS' if len(ops) == 3 and min(ops.values()) >= 10 and sig >= 0.9 else 'FAIL')
        bshare = sum(1 for r in fr if r['burnout'] > 0) / len(fr)
        insuf = None
        rj = load_rej(c)
        if rj:
            insuf = sum(1 for r in rj.values() for t in r['rejected'] if 'insufficient_health' in t)
        print('FB-11', c, 'burnout use share', round(bshare, 3), '(>=0.9) median casts', med([r['burnout'] for r in fr]), '(>=3) games with insufficient_health rejection', insuf, '(0)')
    # P-009 section 9 (unpaired comparison only)
    print('\nP-009 section 9 (unpaired against the previous reports; paired sign tests not run)')
    for c in ('earth_vs_skai', 'fire_vs_skai', 'skai_vs_water'):
        if c not in ms:
            continue
        other = c.replace('_vs_skai', '').replace('skai_vs_', '')
        now = ms[c]['sides'][other]; old = prev[c]['sides'][other] if c in prev else None
        print(' ', c, 'non-Skai side=%s' % other, 'army 300 s median NOW', med([r['army'][1] for r in now]), 'PREV', med([r['army'][1] for r in old]) if old else None,
              '| median end tick NOW', ms[c]['median_end_tick'], 'PREV', prev[c]['median_end_tick'] if c in prev else None,
              '| non-Skai wins NOW', ms[c]['wins'] if ms[c]['wins_label'] == other else ms[c]['n'] - ms[c]['wins'] - ms[c]['undecided'],
              'PREV', (prev[c]['wins'] if prev[c]['wins_label'] == other else prev[c]['n'] - prev[c]['wins'] - prev[c]['undecided']) if c in prev else None)
    for c, k, lim in (('earth_vs_water', 'earth', (24, 60)),):
        if c in ms:
            print('  guard earth_vs_water Earth wins', ms[c]['wins'], 'of 72 (24 to 60)', 'PASS' if lim[0] <= ms[c]['wins'] <= lim[1] else 'FAIL')
    if 'fire_vs_water' in ms:
        print('  guard fire_vs_water Fire wins', ms['fire_vs_water']['wins'], '(not above 71)', 'PASS' if ms['fire_vs_water']['wins'] <= 71 else 'FAIL')
    for c in ('fire_vs_fire', 'earth_vs_earth'):
        if c in ms:
            sh = ms[c]['wins'] / ms[c]['n']; print('  guard', c, 'slot-0 share', round(sh, 3), '(0.25 to 0.75)', 'PASS' if 0.25 <= sh <= 0.75 else 'FAIL')
    print('  towers per slot-game at 300 s (median, mean), every cell with a trace:')
    for c, m in ms.items():
        for k, rows in m['sides'].items():
            t = [r.get('towers300') for r in rows]
            if any(x is not None for x in t):
                print('    %-16s %-8s median %s mean %s' % (c, k, med(t), mean(t)))

def replay_check():
    # The traced re-play must give the batch winner (slot) in every game.
    print('\nREPLAY CHECK (winner of the --trace re-play against the balance record)')
    for cell in CELLS:
        rj = load_rej(cell)
        if not rj or not os.path.exists(cell + '/balance.jsonl'):
            continue
        bad = 0
        for g in load(cell + '/balance.jsonl'):
            o = rj[g['game']]['outcome'] or ''
            want = {'slot0': 'player slot 0', 'slot1': 'player slot 1'}.get(g['result'])
            if want is None or want not in o:
                bad += 1
        print('  %-16s games %d mismatches %d' % (cell, len(rj), bad))

main()
replay_check()
