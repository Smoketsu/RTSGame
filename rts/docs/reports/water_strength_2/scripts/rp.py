# rts/docs/reports/water_strength_2/scripts/rp.py
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
# Re-pin helper: rp(path, old, new, comment) replaces one occurrence of old by new and inserts a comment line above the line that holds it (same indent).
def rp(path, old, new, comment, count=1):
    t = open(path).read()
    assert t.count(old) == count, (path, old, t.count(old))
    lines = t.split("\n")
    out = []
    done = 0
    for l in lines:
        if old in l:
            ind = l[:len(l) - len(l.lstrip())]
            out.append(ind + "// Re-pinned for P-013 option C (water_unit_dry_speed_multiplier 0.85 to 1.0 changes the content digest" + comment)
            l = l.replace(old, new)
            done += 1
        out.append(l)
    open(path, "w").write("\n".join(out))
HASH = "): hash only; end tick, winner and play signature unchanged. Old value %s."
PLAY = " and Water play): play changed (Water units are not slowed on dry ground). Old value %s."
