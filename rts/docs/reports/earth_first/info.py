# rts/docs/reports/earth_first/info.py
# Throwaway summary of the AI cells (information only): wins per matchup, Earth army trained (median and mean per game), game length, Earth mechanics counters. Run from this folder: python3 info.py
import json
import statistics as st

for cell in ('earth_vs_skai', 'earth_vs_water', 'earth_vs_earth'):
    try:
        lines = [json.loads(l) for l in open(cell + '/balance.jsonl')]
    except FileNotFoundError:
        continue
    games = [g for g in lines if 'matchup' in g]
    earth_slots = []
    wins = {}
    for g in games:
        for s in (0, 1):
            if g['slot%d' % s] == 'earth':
                earth_slots.append((g, s))
        wins[g['result']] = wins.get(g['result'], 0) + 1
    print('==', cell, len(games), 'games; results by slot', wins)
    ew = sum(1 for g, s in earth_slots if g['result'] == 'slot%d' % s and cell != 'earth_vs_earth')
    print('Earth wins', ew, 'of', len(earth_slots) if cell != 'earth_vs_earth' else 'n/a')
    ticks = [g['end_tick'] for g in games]
    print('end_tick median', st.median(ticks), 'min', min(ticks), 'max', max(ticks))
    unit_ids = sorted({u for g, s in earth_slots for u in g['summary%d' % s]['trained']})
    for u in unit_ids:
        v = [g['summary%d' % s]['trained'].get(u, 0) for g, s in earth_slots]
        print('  trained %-22s median %5.1f mean %6.2f  games with >0: %d' % (u, st.median(v), st.mean(v), sum(1 for x in v if x)))
    army = {}
    for g, s in earth_slots:
        for u, n in g['summary%d' % s]['trained'].items():
            if u not in ('earth.quarrier',):
                army[u] = army.get(u, 0) + n
    tot = sum(army.values())
    print('  army share of all trained combat units (summed over games):', {u: round(n / tot, 3) for u, n in sorted(army.items())})
    mech = {}
    for g, s in earth_slots:
        for k, n in g['summary%d' % s]['mechanics'].items():
            mech[k] = mech.get(k, 0) + n
    print('  Earth mechanics counters summed over games:', mech)
    if cell != 'earth_vs_earth':
        other = 'skai' if cell == 'earth_vs_skai' else 'water'
        en = [g['summary%d' % (1 - s)] for g, s in earth_slots]
        ea = [g['summary%d' % s] for g, s in earth_slots]
        for k in ('overrun_second', 'worker_losses', 'worker_losses_pre_overrun', 'raid_seconds'):
            print('  %s: earth median %s, %s median %s' % (k, st.median([e.get(k) or 0 for e in ea]), other, st.median([e.get(k) or 0 for e in en])))
        print('  army_supply at 180/300/450 s: earth', [st.median([e['army_supply'][i] for e in ea]) for i in range(3)], other, [st.median([e['army_supply'][i] for e in en]) for i in range(3)])
        tr = {}
        for e in en:
            for u, n in e['trained'].items():
                tr[u] = tr.get(u, 0) + n
        print('  %s trained, summed over games: %s' % (other, dict(sorted(tr.items()))))
        print('  %s mechanics summed: %s' % (other, {k: sum(e['mechanics'].get(k, 0) for e in en) for k in sorted({k for e in en for k in e['mechanics']})}))
    raw = open(cell + '/balance.jsonl').read()
    print('  mentions of raise / recast in the records:', raw.count('raise_ground'), raw.count('recast'), raw.count('ground_raised'))
