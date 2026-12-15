# rts/docs/reports/water_strength_2/scripts/apply_any.py
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
import sys,re
sys.path.insert(0,"/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/p13"); sys.path.insert(0,"rts/docs/reports/water_strength")
paths=sys.argv[1:]; sys.argv=["x"]
import make_variants as mv, apply_a
mv.EXTRA_PLAN_LINES["aa"]=[]
def wb(text):
    s=text.index('\n    "water": {')
    m=re.compile(r'\n    "[a-z]+": \{').search(text,s+5)
    return s,(m.start() if m else text.index('\n  }\n}', s))
mv.water_block=wb
for p in paths: apply_a.run(p); print("edited",p)
