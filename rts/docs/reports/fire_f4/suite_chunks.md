<!-- rts/docs/reports/fire_f4/suite_chunks.md -->
<!-- Log of the full test suite for Fire package F4, run in --filter chunks (split as in rts/docs/reports/ai_abilities_a3a5/suite_chunks.md, plus chunk Ai 7 for the new Fire AI tests). Part of rts/docs/reports/fire_f4. -->
# Fire F4: full suite in chunks

Branch `review/fire-f4` (from `origin/review/ai-abilities-a3a5`, with `origin/review/fire-f2f3` and `origin/main` merged; `origin/main` merged again with F2/F3 and with A3 to A5). Release build: 0 warnings, 0 errors. Run from `rts/`, `--no-build`, two queues at a time.

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai` and `Harness` | `Passed!  - Failed:     0, Passed:   863, Skipped:     0, Total:   863` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33` |
| Replay.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33` |
| Sim.Tests `FightSimTests` + `FightPredictorTests` | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36` |
| Sim.Tests `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163` |
| Sim.Tests `Ai`, 1 (AiArmy, AiBudget, AiConstruction, AiEconomy) | `Passed!  - Failed:     0, Passed:   105, Skipped:     0, Total:   105` |
| Sim.Tests `Ai`, 2 (AiFight, AiHarass, AiIntel, AiKite) | `Passed!  - Failed:     0, Passed:    62, Skipped:     0, Total:    62` |
| Sim.Tests `Ai`, 3 (AiMechanic, AiMidgame, AiOpening, AiPlacement, AiPrerequisite) | `Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86` |
| Sim.Tests `Ai`, 4 (AiProduction, AiRaidDefence, AiResearch, AiSaturation) | `Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69` |
| Sim.Tests `Ai`, 5 (AiThreat, AiVariety, AiWallLine, CycleAi, ReefDefence, SkirmishAi) | `Passed!  - Failed:     0, Passed:    90, Skipped:     0, Total:    90` |
| Sim.Tests `Ai`, 6 (AiAbilityPlan, AiEarthAbility, AiEarthPlan) | `Passed!  - Failed:     0, Passed:    64, Skipped:     0, Total:    64` |
| Sim.Tests `Ai`, 7 (AiFirePlan, AiAirFloor, AiFireAbility: new) | `Passed!  - Failed:     0, Passed:    20, Skipped:     2, Total:    22` |

Total: 863 + 33 + 33 + 36 + 163 + 105 + 62 + 86 + 69 + 90 + 64 + 22 = 1626 tests, 0 failed. The 2 "skipped" in chunk Ai 7 are `Ai2_FireGamesEndDecidedWithoutRejections` for `earth_vs_fire` and `fire_vs_skai`: they end with an NUnit warning (reported as skipped by the runner) because each game has one rejected `build_structure` command, see README.

The pins of smoke, economy_smoke, earth_smoke, fire_smoke, `aggressive_s5` Skai-versus-Water, `aggressive_s3` and the A5 Earth games sit in the first, `Ai` 5 and `Ai` 6/7 chunks and pass at the given values.
