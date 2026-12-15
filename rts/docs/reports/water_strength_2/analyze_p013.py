# rts/docs/reports/water_strength_2/analyze_p013.py
# Analysis of the P-013 option A + C re-measure: reads the --balance records of the new arm (rts/data of review/p013-water), the control arm (rts/data of origin/main at 8e830d1) and the
# aggressive_s5_rxdd information arm from a folder laid out as <folder>/{new,ctl,rxdd}/<cell>/balance.jsonl, and prints the numbers of proposal section 4 (items 1 to 7) as markdown-ready text.
# Usage: python3 analyze_p013.py <folder>. Measurement only; reads files, writes nothing.
import json, math, os, statistics as st, sys
from collections import Counter

# Folder holding the arms. Unit: path.
S = sys.argv[1]

def wilson(w, n, z=1.96):
    """95 percent Wilson interval of w of n, in percent. w: 0..n; n: 1 or more."""
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return round(100 * (c - h), 1), round(100 * (c + h), 1)

def sign_p(a, b):
    """Two-sided exact sign test p for a flips one way and b the other. a, b: 0 or more."""
    n = a + b
    if n == 0:
        return 1.0
    k = min(a, b)
    return min(1.0, 2 * sum(math.comb(n, i) for i in range(k + 1)) / 2 ** n)

def load(arm, cell):
    """Records of one cell keyed by game index, or None when the cell was not run. arm: new, ctl or rxdd."""
    path = '%s/%s/%s/balance.jsonl' % (S, arm, cell)
    if not os.path.exists(path):
        return None
    rows = [json.loads(l) for l in open(path)]
    return {g['game']: g for g in rows if 'matchup' in g}

def slot_of(g, faction):
    """Slot index (0 or 1) of the faction in a record, or None."""
    return 0 if g['slot0'] == faction else (1 if g['slot1'] == faction else None)

def wins(d, faction):
    """Games the faction won in the records d."""
    return sum(1 for g in d.values() if g['result'] == 'slot%d' % slot_of(g, faction))

def med(xs):
    xs = [x for x in xs if x is not None]
    return st.median(xs) if xs else None

def trained(d, faction, unit):
    """Units trained per slot-game of the faction, list over games."""
    return [g['summary%d' % slot_of(g, faction)]['trained'].get(unit, 0) for g in d.values()]

def mech(d, faction, key):
    """Mechanic event counts per slot-game of the faction."""
    return [g['summary%d' % slot_of(g, faction)]['mechanics'].get(key, 0) for g in d.values()]

def compare(a, b):
    """Paired comparison of two arms over the same game indices: games differing in result, end tick, play signature, state hash."""
    ks = sorted(set(a) & set(b))
    r = sum(1 for k in ks if a[k]['result'] != b[k]['result'])
    e = sum(1 for k in ks if a[k]['end_tick'] != b[k]['end_tick'])
    p = sum(1 for k in ks if a[k]['play_signature'] != b[k]['play_signature'])
    h = sum(1 for k in ks if a[k]['state_hash'] != b[k]['state_hash'])
    return len(ks), r, e, p, h

def row(label, d, faction):
    """One line of Water information for the faction in the records d."""
    n = len(d)
    w = wins(d, faction)
    return '%s: %s wins %d of %d (Wilson %s); undecided %d; median end tick %s' % (label, faction, w, n, wilson(w, n), sum(1 for g in d.values() if g['result'] not in ('slot0', 'slot1')), med([g['end_tick'] for g in d.values()]))

for cell, bar in (('fire_vs_water', 'bar 1: Water wins >= 12 of 72'), ('earth_vs_water', 'bar 2: Earth wins 47 to 60 of 72'), ('skai_vs_water', 'item 3: reported, aim >= control')):
    new = load('new', cell); ctl = load('ctl', cell)
    first = cell.split('_')[0]
    print('==', cell, '(%s)' % bar)
    if new is None:
        print('  new arm missing'); continue
    print('  new :', row('new', new, 'water'), '| %s wins %d' % (first, wins(new, first)))
    if ctl:
        print('  ctl :', row('ctl', ctl, 'water'), '| %s wins %d' % (first, wins(ctl, first)))
        ks = sorted(set(new) & set(ctl))
        up = sum(1 for k in ks if new[k]['result'] == 'slot%d' % slot_of(new[k], 'water') and ctl[k]['result'] != 'slot%d' % slot_of(ctl[k], 'water'))
        dn = sum(1 for k in ks if ctl[k]['result'] == 'slot%d' % slot_of(ctl[k], 'water') and new[k]['result'] != 'slot%d' % slot_of(new[k], 'water'))
        print('  Water flips: to Water only in new %d, to the opponent only in new %d, sign p %.4f (information: the arms differ in data, so games are paired by seed only)' % (up, dn, sign_p(up, dn)))
    print('  digests new', {g['content_digest'] for g in new.values()}, 'ctl', {g['content_digest'] for g in ctl.values()} if ctl else None)
    # Item 6 and 7 numbers.
    for tag, d in (('new', new), ('ctl', ctl)):
        if not d: continue
        sp = trained(d, 'water', 'water.spoutling'); lv = trained(d, 'water', 'water.leviathan')
        dz = mech(d, first, 'burnout_doused') if first == 'fire' else None
        print('  %s Spoutlings per Water slot-game: median %s mean %.1f; Leviathans mean %.2f median %s%s' % (tag, med(sp), st.mean(sp), st.mean(lv), med(lv), '; burnout_doused per Fire slot-game mean %.1f median %s' % (st.mean(dz), med(dz)) if dz else ''))
        a3 = [g['summary%d' % slot_of(g, 'water')]['army_supply'][1] for g in d.values()]
        a4 = [g['summary%d' % slot_of(g, 'water')]['army_supply'][2] for g in d.values()]
        print('  %s Water army supply median at 300 s %s, 450 s %s' % (tag, med(a3), med(a4)))
        c = Counter(); cw = Counter()
        for g in d.values():
            s = slot_of(g, 'water'); o = g['opening%d' % s]; c[o] += 1; cw[o] += g['result'] == 'slot%d' % s
        print('  %s Water wins by opening: %s' % (tag, {k: '%d of %d' % (cw[k], c[k]) for k in sorted(c)}))
    if ctl and cell == 'fire_vs_water':
        a = med(trained(new, 'water', 'water.spoutling')); b = med(trained(ctl, 'water', 'water.spoutling'))
        print('  item 6: median Spoutlings new %s against control %s: ratio %.3f (bar >= 1.2)' % (a, b, a / b if b else float('inf')))

print('== water_vs_water (bar 4: slot 0 wins 6 to 18 of 24)')
ww = load('new', 'water_vs_water')
if ww:
    s0 = sum(1 for g in ww.values() if g['result'] == 'slot0'); s1 = sum(1 for g in ww.values() if g['result'] == 'slot1')
    print('  slot 0 wins %d, slot 1 wins %d, undecided %d of %d' % (s0, s1, len(ww) - s0 - s1, len(ww)), 'median end tick', med([g['end_tick'] for g in ww.values()]))

print('== item 5: collateral cells, new against control (no Water unit plays in them; they can differ only through the content digest)')
for cell in ('fire_vs_skai', 'earth_vs_skai', 'earth_vs_fire', 'fire_vs_fire', 'earth_vs_earth', 'skai_vs_skai'):
    a = load('new', cell); b = load('ctl', cell)
    if a is None or b is None:
        print(' ', cell, 'missing'); continue
    n, r, e, p, h = compare(a, b)
    first = cell.split('_')[0]
    fw = lambda d: sum(1 for g in d.values() if g['result'] == 'slot0')
    print('  %s: games %d; differing result %d, end tick %d, play signature %d, state hash %d; slot 0 wins new %d control %d' % (cell, n, r, e, p, h, fw(a), fw(b)))

print('== information: aggressive_s5_rxdd in both slots, new data, 24 games')
for cell in ('fire_vs_water', 'earth_vs_water', 'skai_vs_water'):
    d = load('rxdd', cell)
    if d:
        print(' ', row(cell, d, 'water'), '| %s wins %d' % (cell.split('_')[0], wins(d, cell.split('_')[0])))
