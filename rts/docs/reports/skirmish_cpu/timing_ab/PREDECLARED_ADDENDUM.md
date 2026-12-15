<!-- rts/docs/reports/skirmish_cpu/timing_ab/PREDECLARED_ADDENDUM.md: one extra predictor comparison (C2, bars B1 to B7) added to PREDECLARED.md before it was run; written after the fight sweep of B had started and before any bar or held-out result was seen. -->
# Addendum: predictor bars on the held-out set (C2)

The bars B1 to B7 of `fight_predictor_v2.md` section 6 are judged only on extended records, which only `heldout.json` and `heldout2.json` produce (Skai and Water units only; the Earth and Fire units are not in them). C2 runs the second held-out set, the one the P-006 v2b report used, under both arms, with the same candidate and baseline as that report:

1. `dotnet $H --data $D --fights --fight-settings rts/data/scripts/fights/heldout2.json --jobs 2 --out $S/<arm>/heldout`
2. `dotnet $H --data $D --predict-fights --profile aggressive_s5_fp2 --baseline-profile aggressive_s5 --from $S/<arm>/heldout/fights.jsonl --fight-settings rts/data/scripts/fights/heldout2.json --out $S/<arm>/heldout_predict`

Reported: the bar table (PASS, FAIL, UNJUDGED) and the last PREDICT line per arm. No bar is changed and nothing gates on them. The earlier sweep (B and C of PREDECLARED.md, `fire_faction.json`) is unaffected and its numbers stand.
