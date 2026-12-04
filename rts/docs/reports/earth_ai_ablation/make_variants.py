# rts/docs/reports/earth_ai_ablation/make_variants.py
# Throwaway: copies rts/data to <out>/<variant>/data and edits only the earth plan of ai/aggressive_s5.json there (never the repository) for the Earth AI ablation (P-011).
# Usage: python3 make_variants.py <repo>/rts/data <out> A B C D F G H I J
# A shipped; B no abilities object; C openings weights 40/0/0 (earth_standard only); D = B + C (pre-ability control);
# F casters only (no raise_ground, grounding, recast; openings kept); G = F + C; H shipped but Guardian per_army_supply 32 and max 1;
# I = H with opening weights earth_standard 70, earth_guardian_line 0, earth_siege 30 (P-011 options O-1 and O-2 together);
# J = C with Guardian per_army_supply 60 and max 1 (late Guardian tech, earth_standard only).
import re, shutil, sys, os

def earth_span(lines):
    # first and last line index of the "earth" plan object (brace matching from the line '    "earth": {').
    start = next(i for i, l in enumerate(lines) if l.rstrip() == '    "earth": {')
    depth = 0
    for i in range(start, len(lines)):
        depth += lines[i].count('{') - lines[i].count('}')
        if depth == 0:
            return start, i
    raise SystemExit('earth plan not closed')

def block(lines, lo, hi, key):
    # [first, last] line of '"<key>": {' inside lines[lo..hi], the comment line above included.
    s = next(i for i in range(lo, hi) if lines[i].strip().startswith('"%s": {' % key))
    depth = 0
    for e in range(s, hi):
        depth += lines[e].count('{') - lines[e].count('}')
        if depth == 0:
            break
    return (s - 1 if lines[s - 1].strip().startswith('//') else s), e

def drop(lines, key, sub=None):
    lo, hi = earth_span(lines)
    if sub:
        lo, hi = block(lines, lo, hi, sub)
    s, e = block(lines, lo, hi, key)
    del lines[s:e + 1]

def standard_only(lines):
    lo, hi = earth_span(lines)
    for i in range(lo, hi):
        if re.search(r'"id": "earth_(guardian_line|siege)"', lines[i]):
            j = next(k for k in range(i, hi) if '"weight"' in lines[k])
            lines[j] = re.sub(r'"weight": \d+', '"weight": 0', lines[j])

def weights(lines, w):
    # sets the weight of each named earth opening.
    lo, hi = earth_span(lines)
    for i in range(lo, hi):
        m = re.search(r'"id": "(earth_\w+)"', lines[i])
        if m and m.group(1) in w:
            j = next(k for k in range(i, hi) if '"weight"' in lines[k])
            lines[j] = re.sub(r'"weight": \d+', '"weight": %d' % w[m.group(1)], lines[j])

def guardian(lines, per, mx):
    lo, hi = earth_span(lines)
    s, e = block(lines, lo, hi, 'earth.guardian')
    for k in range(s, e):
        lines[k] = re.sub(r'"per_army_supply": \d+', '"per_army_supply": %d' % per, lines[k])
        lines[k] = re.sub(r'"max": \d+', '"max": %d' % mx, lines[k])

src, out = sys.argv[1], sys.argv[2]
for v in sys.argv[3:]:
    dst = os.path.join(out, v, 'data')
    shutil.rmtree(dst, ignore_errors=True)
    shutil.copytree(src, dst)
    p = os.path.join(dst, 'ai', 'aggressive_s5.json')
    lines = open(p).read().split('\n')
    if v in ('B', 'D'):
        drop(lines, 'abilities')
    if v in ('C', 'D', 'G', 'J'):
        standard_only(lines)
    if v in ('F', 'G'):
        for k in ('grounding', 'raise_ground', 'recast'):
            drop(lines, k, 'abilities')
        # the casters block is now the last member: remove the trailing comma it keeps.
        lo, hi = earth_span(lines)
        s, e = block(lines, lo, hi, 'casters')
        lines[e] = lines[e].rstrip().rstrip(',')
    if v in ('H', 'I'):
        guardian(lines, 32, 1)
    if v == 'J':
        guardian(lines, 60, 1)
    if v == 'I':
        weights(lines, {'earth_standard': 70, 'earth_guardian_line': 0, 'earth_siege': 30})
    open(p, 'w').write('\n'.join(lines))
    print(v, dst)
