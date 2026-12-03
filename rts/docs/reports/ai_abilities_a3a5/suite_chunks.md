<!-- rts/docs/reports/ai_abilities_a3a5/suite_chunks.md -->
<!-- Log of the full test suite for the AI abilities packages A3 to A5, run in --filter chunks (split as in rts/docs/reports/ai_abilities_a1a2/suite_chunks.md). Part of rts/docs/reports/ai_abilities_a3a5. -->
# AI abilities A3 to A5: full suite in chunks

Branch `review/ai-abilities-a3a5`, code commit `1405662` (after the merge of `origin/main` with Fire F1, `bfa6ccd`). Release build: 0 warnings, 0 errors. Run from `rts/`, `--no-build`, two queues at a time. The pins of smoke, economy_smoke, earth_smoke, `aggressive_s5` and `aggressive_s3` sit in the first, fourth and `Ai` chunks and pass at the F1 values.

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai` and `Harness` | `Passed!  - Failed:     0, Passed:   827, Skipped:     0, Total:   827` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33` |
| Replay.Tests | `Passed!  - Failed:     0, Passed:    32, Skipped:     0, Total:    32` |
| Sim.Tests `FightSimTests` + `FightPredictorTests` | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36` |
| Sim.Tests `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163` |
| Sim.Tests `Ai`, 1 (AiArmy, AiBudget, AiConstruction, AiEconomy) | `Passed!  - Failed:     0, Passed:   105, Skipped:     0, Total:   105` |
| Sim.Tests `Ai`, 2 (AiFight, AiHarass, AiIntel, AiKite) | `Passed!  - Failed:     0, Passed:    62, Skipped:     0, Total:    62` |
| Sim.Tests `Ai`, 3 (AiMechanic, AiMidgame, AiOpening, AiPlacement, AiPrerequisite) | `Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86` |
| Sim.Tests `Ai`, 4 (AiProduction, AiRaidDefence, AiResearch, AiSaturation) | `Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69` |
| Sim.Tests `Ai`, 5 (AiThreat, AiVariety, AiWallLine, CycleAi, ReefDefence, SkirmishAi) | `Passed!  - Failed:     0, Passed:    90, Skipped:     0, Total:    90` |
| Sim.Tests `Ai`, 6 (AiAbilityPlan, AiEarthAbility, AiEarthPlan) | `Passed!  - Failed:     0, Passed:    63, Skipped:     0, Total:    63` |

Total: 827 + 33 + 32 + 36 + 163 + 105 + 62 + 86 + 69 + 90 + 63 = 1566 tests, 0 failed, 0 skipped. `--list-tests` of Sim.Tests gives 1495 distinct names against 1501 test runs in the Sim.Tests chunks (parameterised cases and a few filters that overlap); I did not reconcile the six.
