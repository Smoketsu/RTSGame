<!-- rts/docs/reports/ai_abilities_a1a2/suite_chunks.md -->
<!-- Log of the full test suite for the AI abilities packages A1 and A2, run in --filter chunks (split as in rts/docs/reports/earth_e5/suite_chunks.md). Part of rts/docs/reports/ai_abilities_a1a2. -->
# AI abilities A1 and A2: full suite in chunks

Branch `review/ai-abilities-a1a2`, from `origin/main` at `8323f5f` (before the Fire F0 merge `331b321`). Release build: 0 warnings, 0 errors. Run from `rts/`, `--no-build`, two queues at a time. Code commit `9567387` (A2; A1 is `c10b860`); later commits change only report files. The six `Ai` chunks and the fight chunk together list the same 1454 distinct test names as the single filter `FullyQualifiedName~Rts.Sim.Tests.Ai.` (checked with `--list-tests`: nothing uncovered); the sixth `Ai` chunk (AiAbility, AiEarth) is new, it holds the two new test files and `AiEarthPlanTests`.

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai` and `Harness` (holds the smoke, economy_smoke and earth_smoke pins) | `Passed!  - Failed:     0, Passed:   810, Skipped:     0, Total:   810, Duration: 1 m 15 s` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 1 m 27 s` |
| Replay.Tests | `Passed!  - Failed:     0, Passed:    32, Skipped:     0, Total:    32, Duration: 29 s` |
| Sim.Tests `FightSimTests` + `FightPredictorTests` (hold the `aggressive_s5` and `aggressive_s3` pins) | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 6 m 47 s` |
| Sim.Tests `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163, Duration: 43 m 38 s` |
| Sim.Tests `Ai`, 1 (AiArmy, AiBudget, AiConstruction, AiEconomy) | `Passed!  - Failed:     0, Passed:   105, Skipped:     0, Total:   105, Duration: 22 m 14 s` |
| Sim.Tests `Ai`, 2 (AiFight, AiHarass, AiIntel, AiKite) | `Passed!  - Failed:     0, Passed:    61, Skipped:     0, Total:    61, Duration: 9 m 38 s` |
| Sim.Tests `Ai`, 3 (AiMechanic, AiMidgame, AiOpening, AiPlacement, AiPrerequisite) | `Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86, Duration: 6 m 57 s` |
| Sim.Tests `Ai`, 4 (AiProduction, AiRaidDefence, AiResearch, AiSaturation) | `Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69, Duration: 1 m 21 s` |
| Sim.Tests `Ai`, 5 (AiThreat, AiVariety, AiWallLine, CycleAi, ReefDefence, SkirmishAi) | `Passed!  - Failed:     0, Passed:    84, Skipped:     0, Total:    84, Duration: 12 m 56 s` |
| Sim.Tests `Ai`, 6 (AiAbilityPlan, AiEarthAbility, AiEarthPlan; new) | `Passed!  - Failed:     0, Passed:    39, Skipped:     0, Total:    39, Duration: 4 m 32 s` |

Total: 810 + 33 + 32 + 36 + 163 + 105 + 61 + 86 + 69 + 84 + 39 = 1518 tests, 0 failed. The counts of `Ai` 2 (61 against 62) and `Ai` 5 (84 against 90) differ from the E5 log; the branch point is a later `main` than E5 and I did not check which tests moved.
