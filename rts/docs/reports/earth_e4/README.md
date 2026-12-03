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

## Why 46 Lancers against 29 Bruisers (diagnosis only; no weight or key changed)

Cause, from the code and the trace: `aggressive_s5.json` has `use_counter_mix: true` (line 108, with `counter_weight` 0.7, `counter_full_confidence_supply` 8). `AiBrain.cs` line 1276 builds the army mix from `AiCounter.Mix(...)` instead of the plan's `composition`; `AiCounter.Integers` blends `(1 - k)` of the plan weights with `k` of a counter share scored against the enemy units the AI has seen, where `k` rises to 0.7 once 8 supply of enemy army is known. So once Water's army is sighted, only 30 percent of the mix is the plan's 55/5/5; 70 percent goes to whichever pool units score best against Water, and the trace shows that is the Lancer. P0's army in the Water game (from the trace): 1 Bruiser and 1 Sentinel at 120 s, 10 Bruisers and 1 Lancer at 240 s (plan mix, enemy barely seen), 11 Bruisers and 8 Lancers at 300 s, 15 Bruisers and 27 Lancers at 480 s. Rare float, production-building mix and supply do not explain it: Earth units here cost no rare, and 8 Forge Rings were built.

Finding for the developer: the plan as written cannot produce the spec's measured `earth_ai_mix` ratio in games under `aggressive_s5`, because the profile's counter-mix overrides the plan's composition once the enemy is seen. The 55/5/5 weights only describe the opening and the 30 percent base share. The ratio would hold only with `use_counter_mix` off, which is a profile key and was not touched. I did not instrument the counter scores, so "Lancer scores best against Water" is inferred from the trace, not read from the scores.
