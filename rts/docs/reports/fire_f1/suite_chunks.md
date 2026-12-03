<!-- rts/docs/reports/fire_f1/suite_chunks.md -->
<!-- Log of the full test suite for Fire package F1, run in --filter chunks. Part of rts/docs/reports/fire_f1. -->
# Fire F1: full suite in chunks

Branch `review/fire-f1`. Build: `dotnet build rts/RtsGame.sln -c Release`, 0 warnings, 0 errors. Run from `rts/`, `dotnet test tests/<project> -c Release --no-build`, at most two chunks at a time, on the final code (the commit that holds the last pin edit; later commits change only report files). The first Sim.Tests run, before the inventory edits and pins, failed 13 tests (the inventory and pin edits listed in `README.md`); the second run of the same chunk and every chunk below passed on the final code. The Harness chunk and the `FightSimTests` chunk also ran once on an earlier build (163 passed; the `FightSimTests` trace pin failed once, before it was re-pinned) and are re-run below on the final code.

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai` and `Harness`, and without `FightSimTests` and `FightPredictorTests` (includes the 10 new `FireDataTests`) | `Passed!  - Failed:     0, Passed:   820, Skipped:     0, Total:   820, Duration: 1 m 10 s` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 48 s` |
| Replay.Tests | `Passed!  - Failed:     0, Passed:    32, Skipped:     0, Total:    32, Duration: 20 s` |
| Sim.Tests `FightSimTests` + `FightPredictorTests` (hold the `aggressive_s5` and `aggressive_s3` pins) | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 4 m 18 s` |
| Sim.Tests `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163, Duration: 34 m 23 s` |
| Sim.Tests `Ai`, 1 (AiArmy, AiBudget, AiConstruction, AiEconomy) | `Passed!  - Failed:     0, Passed:   105, Skipped:     0, Total:   105, Duration: 15 m 34 s` |
| Sim.Tests `Ai`, 2 (AiEarth, AiFight, AiHarass, AiIntel, AiKite) | `Passed!  - Failed:     0, Passed:    66, Skipped:     0, Total:    66, Duration: 12 m 3 s` |
| Sim.Tests `Ai`, 3 (AiMechanic, AiMidgame, AiOpening, AiPlacement, AiPrerequisite) | `Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86, Duration: 6 m 47 s` |
| Sim.Tests `Ai`, 4 (AiProduction, AiRaidDefence, AiResearch, AiSaturation) | `Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69, Duration: 1 m 31 s` |
| Sim.Tests `Ai`, 5 (AiThreat, AiVariety, AiWallLine, CycleAi, ReefDefence, SkirmishAi) | `Passed!  - Failed:     0, Passed:    90, Skipped:     0, Total:    90, Duration: 12 m 29 s` |

Total: 820 + 33 + 32 + 36 + 163 + 105 + 66 + 86 + 69 + 90 = 1500 tests, 0 failed. Compared with Earth E5 (1486): 10 new `FireDataTests`, 4 `AiEarthPlanTests` that E5's five Ai filters did not name (the Ai 2 filter here adds `AiEarth`).
