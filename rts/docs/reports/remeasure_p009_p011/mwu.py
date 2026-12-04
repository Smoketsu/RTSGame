# rts/docs/reports/remeasure_p009_p011/mwu.py
# Throwaway: unpaired two-sided Mann-Whitney U test (normal approximation with tie correction) of the P-009 section 9 quantities PE-1 (non-Skai army supply at 300 s) and PE-2 (end tick) against the previous report of each Skai cell. The bars ask for a paired sign test; this is the unpaired substitute. Run from this folder: python3 mwu.py > mwu_out.txt
import json, math, statistics as st
R = '..'
CELLS = {'earth_vs_skai': ('earth', R + '/ai_abilities_am/earth_vs_skai/balance.jsonl'), 'fire_vs_skai': ('fire', R + '/fire_fm/fire_vs_skai/balance.jsonl'), 'skai_vs_water': ('water', R + '/ai_water_fixes/self_s5/balance.jsonl')}
def load(p, cell):
    return [g for g in (json.loads(l) for l in open(p)) if g.get('matchup') == cell]
def mwu(a, b):
    allv = sorted(a + b); n1, n2 = len(a), len(b)
    ranks = {}
    i = 0
    while i < len(allv):
        j = i
        while j + 1 < len(allv) and allv[j + 1] == allv[i]: j += 1
        ranks[allv[i]] = (i + j) / 2 + 1; i = j + 1
    r1 = sum(ranks[x] for x in a); u1 = r1 - n1 * (n1 + 1) / 2
    N = n1 + n2; ties = sum(allv.count(v) ** 3 - allv.count(v) for v in set(allv))
    var = n1 * n2 / 12 * ((N + 1) - ties / (N * (N - 1)))
    z = (u1 - n1 * n2 / 2) / math.sqrt(var)
    return z, math.erfc(abs(z) / math.sqrt(2))
for cell, (side, prev) in CELLS.items():
    now = load(cell + '/balance.jsonl', cell); old = load(prev, cell)
    def army(gs):
        out = []
        for g in gs:
            for s in (0, 1):
                if g['slot%d' % s] == side:
                    v = g['summary%d' % s]['army_supply'][1]
                    if v is not None: out.append(v)
        return out
    for name, a, b in (('PE-1 %s army 300 s' % side, army(now), army(old)), ('PE-2 end tick', [g['end_tick'] for g in now], [g['end_tick'] for g in old])):
        z, p = mwu(a, b)
        print('%-15s %-22s now median %s (n %d) previous median %s (n %d) z %.2f p %.4f' % (cell, name, st.median(a), len(a), st.median(b), len(b), z, p))
