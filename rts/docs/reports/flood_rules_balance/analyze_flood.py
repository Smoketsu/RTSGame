# rts/docs/reports/flood_rules_balance/analyze_flood.py
# Analysis of the flood-rules balance A/B: reads <folder>/{ctl,new}/<cell>/balance.jsonl (and optional <folder>/{ctl,new}_rerun/<cell>) and prints the tables of PREDECLARED.md,
# and writes games.csv (one row per game and arm). Measurement only. Usage: python3 -I analyze_flood.py <folder> <csv output path>
import csv, json, math, os, statistics as st, sys
from collections import Counter

# Folder holding the arms. Unit: path.
S = sys.argv[1]
# CSV output path. Unit: path.
CSV = sys.argv[2]
# Water pairings, the mirror and the non-Water identity cells, in report order. Unit: matchup ids.
WATER = ['fire_vs_water', 'earth_vs_water', 'skai_vs_water']
MIRROR = 'water_vs_water'
OTHER = ['earth_vs_fire', 'fire_vs_skai', 'earth_vs_skai']

def wilson(w, n, z=1.96):
    """95 percent Wilson interval of w of n, in percent. w: 0..n; n: 1 or more."""
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return '%.1f to %.1f' % (100 * (c - h), 100 * (c + h))

def sign_p(a, b):
    """Two-sided exact sign-test p for a discordant pairs one way and b the other. a, b: 0 or more."""
    n = a + b
    if n == 0:
        return 1.0
    k = min(a, b)
    return min(1.0, 2 * sum(math.comb(n, i) for i in range(k + 1)) / 2 ** n)

def load(arm, cell):
    """Game records of one cell keyed by game index, or None when absent. arm: folder name such as ctl, new, ctl_rerun."""
    path = '%s/%s/%s/balance.jsonl' % (S, arm, cell)
    if not os.path.exists(path):
        return None
    return {g['game']: g for g in (json.loads(l) for l in open(path)) if 'matchup' in g}

def slot_of(g, faction):
    """Slot (0 or 1) of the faction in a record, or None."""
    return 0 if g['slot0'] == faction else (1 if g['slot1'] == faction else None)

def won(g, faction):
    """True when the faction won the game record g."""
    return g['result'] == 'slot%d' % slot_of(g, faction)

def decided(g):
    """True when the game has a winner."""
    return g['result'] in ('slot0', 'slot1')

def mech_keys(d):
    """Sorted mechanic and trained counter names seen in the records d that mention water terrain (flood, boil, spill, evap, tide)."""
    ks = set()
    for g in d.values():
        for s in ('summary0', 'summary1'):
            for k in g.get(s, {}).get('mechanics', {}):
                ks.add(k)
    return sorted(ks)

ctl_all = {}; new_all = {}   # records per cell and arm. Unit: dict cell -> dict game -> record.
rows = []   # CSV rows. Unit: list of lists.
print('== Water pairings (Water wins of the cell; paired by game index, same derived seed in both arms)')
for cell in WATER:
    c = load('ctl', cell); n = load('new', cell)
    if not c or not n:
        print(cell, 'missing'); continue
    ctl_all[cell] = c; new_all[cell] = n
    ks = sorted(set(c) & set(n))
    wc = sum(won(c[k], 'water') for k in ks); wn = sum(won(n[k], 'water') for k in ks)
    both = sum(won(c[k], 'water') and won(n[k], 'water') for k in ks)
    co = sum(won(c[k], 'water') and not won(n[k], 'water') for k in ks)
    no = sum(not won(c[k], 'water') and won(n[k], 'water') for k in ks)
    neither = len(ks) - both - co - no
    p = sign_p(co, no)
    print('%s: games %d; Water wins control %d (Wilson %s), candidate %d (Wilson %s)' % (cell, len(ks), wc, wilson(wc, len(ks)), wn, wilson(wn, len(ks))))
    print('   paired: both %d, control only %d, candidate only %d, neither %d; sign-test p %.4f -> %s' % (both, co, no, neither, p, 'MOVED' if p < 0.05 else 'not moved'))
    for tag, d in (('ctl', c), ('new', n)):
        for so in (0, 1):
            sub = [g for g in d.values() if slot_of(g, 'water') == so]
            print('   %s Water in slot %d: wins %d of %d' % (tag, so, sum(won(g, 'water') for g in sub), len(sub)))
        print('   %s median end tick %s; undecided %d; distinct final (state) hashes %d of %d; content_digest %s' % (tag, st.median(g['end_tick'] for g in d.values()), sum(not decided(g) for g in d.values()), len({g['state_hash'] for g in d.values()}), len(d), sorted({g['content_digest'] for g in d.values()})))
    diff = [k for k in ks if c[k]['state_hash'] != n[k]['state_hash']]
    print('   games with a different state hash between arms: %d of %d; different winner %d; different end tick %d; different play signature %d' % (len(diff), len(ks), sum(c[k]['result'] != n[k]['result'] for k in ks), sum(c[k]['end_tick'] != n[k]['end_tick'] for k in ks), sum(c[k]['play_signature'] != n[k]['play_signature'] for k in ks)))

print('== Water mirror (no test)')
c = load('ctl', MIRROR); n = load('new', MIRROR)
for tag, d in (('ctl', c), ('new', n)):
    if d:
        ctl_all[MIRROR] = c; new_all[MIRROR] = n
        print('%s: games %d; slot 0 wins %d, slot 1 wins %d, undecided %d; median end tick %s; distinct hashes %d' % (tag, len(d), sum(g['result'] == 'slot0' for g in d.values()), sum(g['result'] == 'slot1' for g in d.values()), sum(not decided(g) for g in d.values()), st.median(g['end_tick'] for g in d.values()), len({g['state_hash'] for g in d.values()})))
if c and n:
    ks = sorted(set(c) & set(n))
    print('   differing winner %d, end tick %d, play signature %d of %d' % (sum(c[k]['result'] != n[k]['result'] for k in ks), sum(c[k]['end_tick'] != n[k]['end_tick'] for k in ks), sum(c[k]['play_signature'] != n[k]['play_signature'] for k in ks), len(ks)))

print('== Non-Water identity check (expected: same winner, end tick and play signature; state hash differs by the digest)')
for cell in OTHER:
    c = load('ctl', cell); n = load('new', cell)
    if not c or not n:
        print(cell, 'missing'); continue
    ctl_all[cell] = c; new_all[cell] = n
    ks = sorted(set(c) & set(n))
    r = [k for k in ks if c[k]['result'] != n[k]['result']]; e = [k for k in ks if c[k]['end_tick'] != n[k]['end_tick']]; p = [k for k in ks if c[k]['play_signature'] != n[k]['play_signature']]
    h = [k for k in ks if c[k]['state_hash'] != n[k]['state_hash']]
    print('%s: games %d; differing winner %d, end tick %d, play signature %d, state hash %d; median end tick ctl %s new %s; undecided ctl %d new %d%s' % (cell, len(ks), len(r), len(e), len(p), len(h), st.median(g['end_tick'] for g in c.values()), st.median(g['end_tick'] for g in n.values()), sum(not decided(g) for g in c.values()), sum(not decided(g) for g in n.values()), '   *** DIFFERENCE: the change reaches a game without Water ***' if (r or e or p) else ''))

print('== Counters the harness records (union over all games and arms; look for water terrain counters)')
for tag, allc in (('ctl', ctl_all), ('new', new_all)):
    ks = set()
    for d in allc.values():
        ks |= set(mech_keys(d))
    print(tag, sorted(ks))
print('== Water-related mechanic counters (sum over all games and both slots of the cell; the only water telemetry in the records; no boil or spill counter exists)')
for cell in WATER + [MIRROR, 'earth_vs_fire']:
    for tag, allc in (('ctl', ctl_all), ('new', new_all)):
        d = allc.get(cell)
        if d:
            tot = Counter()   # counter name -> sum. Unit: events.
            for g in d.values():
                for sl in ('summary0', 'summary1'):
                    for k, v in g[sl]['mechanics'].items():
                        if k in ('flood_source', 'drench', 'raise_ground', 'downdraft', 'burnout_doused', 'scorching'):
                            tot[k] += v
            print('%s %s: %s' % (cell, tag, dict(sorted(tot.items()))))
print('seeds equal in both arms for every game:', all(ctl_all[c][k]['seed'] == new_all[c][k]['seed'] for c in ctl_all if c in new_all for k in ctl_all[c]))
print('top-level record keys:', sorted({k for d in list(ctl_all.values())[:1] for g in list(d.values())[:1] for k in g}))

print('== Reproduction (re-run folders ctl_rerun, new_rerun, same command)')
for arm in ('ctl', 'new'):
    for cell in WATER + [MIRROR] + OTHER:
        a = load(arm, cell); b = load(arm + '_rerun', cell)
        if a and b:
            print('%s %s: %d games, state hashes identical %s, play signatures identical %s' % (arm, cell, len(b), all(a[k]['state_hash'] == b[k]['state_hash'] for k in b), all(a[k]['play_signature'] == b[k]['play_signature'] for k in b)))

with open(CSV, 'w', newline='') as f:
    w = csv.writer(f)
    w.writerow(['arm', 'cell', 'game', 'seed', 'slot0', 'slot1', 'opening0', 'opening1', 'result', 'end_tick', 'state_hash', 'play_signature', 'content_digest', 'water_won'])
    for arm, allc in (('ctl', ctl_all), ('new', new_all)):
        for cell in sorted(allc):
            for k in sorted(allc[cell]):
                g = allc[cell][k]
                w.writerow([arm, cell, k, g['seed'], g['slot0'], g['slot1'], g['opening0'], g['opening1'], g['result'], g['end_tick'], g['state_hash'], g['play_signature'], g['content_digest'], (int(won(g, 'water')) if slot_of(g, 'water') is not None else '')])
