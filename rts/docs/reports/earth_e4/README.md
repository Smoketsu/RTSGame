<!-- rts/docs/reports/earth_e4/README.md -->
# Earth E4: AI plan and harness cells, AI-2 game results

Single games, `prototype_1v1`, seed 20261026, `aggressive_s5` on both sides, time limit 2400 s, Earth in slot 0. Run with `--trace` through `rts/tools/BalanceHarness` (Release); the same games pass in `AiEarthPlanTests` (Debug). No tuning was done: the plan is the spec's values as written.

| Game | Result | End tick | Issued | Rejected | Top rejection reasons | Earth built |
|---|---|---|---|---|---|---|
| earth_vs_skai | slot1 (Skai) wins, decided | 10530 | 4500 | 0 | none | Forge Ring 7, Column Cluster 4, Quarry Hub 4, Gravity Spire 3, Resonance Vault 1; trained Quarrier 33, Bruiser 44, Lancer 26, Sentinel 8 |
| earth_vs_water | slot0 (Earth) wins, decided | 10354 | 2965 | 0 | none | Forge Ring 8, Column Cluster 9, Quarry Hub 4, Resonance Vault 1; trained Quarrier 30, Bruiser 29, Lancer 46, Sentinel 5 |

Records: earth_vs_skai state_hash `3551aa479a75c8fe`, earth_vs_water `d6513da687b6a92a`. Issued and rejected are summed from the `cmds=` and `rejected=` columns of the trace.

Observations (not acted on):
- Earth lost to Skai. Kiting (Q-10) is the spec's named check: one game does not say whether it was the cause; Earth lost 4 Bruisers, 2 Lancers and a Titan in the last interval. This is for E-M.
- Trained Lancers (26, 46) exceed the 55:5:5 weights' share of Bruisers in the water game (46 Lancers to 29 Bruisers). Cause not diagnosed; likely the AI's own rules (counter or filler choices), not checked.
