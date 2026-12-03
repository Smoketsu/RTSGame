<!-- rts/docs/reports/fire_f0/suite_chunks.md -->
<!-- Log of the full test suite for Fire package F0 (FC-1, IShotFiredHook), run in --filter chunks. Part of rts/docs/reports/fire_f0. -->
# Fire F0: full suite in chunks

Branch `review/fire-f0`, code commit `9ad5dd1` (later commits change only report files). Release build: 0 warnings, 0 errors. Two chunk lanes ran side by side, `--no-build`.

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai` and `Harness` (includes the 7 new `ShotFiredHookTests` and the smoke, economy_smoke and earth_smoke pins) | `Passed!  - Failed:     0, Passed:   817, Skipped:     0, Total:   817, Duration: 32 s` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 46 s` |
| Replay.Tests | `Passed!  - Failed:     0, Passed:    32, Skipped:     0, Total:    32, Duration: 21 s` |
| `FightSimTests` + `FightPredictorTests` (`aggressive_s5`, `aggressive_s3` pins) | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 3 m 40 s` |
| `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163, Duration: 33 m 56 s` |
| `Ai` 1 (AiArmy, AiBudget, AiConstruction, AiEconomy, AiEarthPlan) | `Passed!  - Failed:     0, Passed:   109, Skipped:     0, Total:   109, Duration: 16 m 34 s` |
| `Ai` 2 (AiFight, AiHarass, AiIntel, AiKite) | `Passed!  - Failed:     0, Passed:    62, Skipped:     0, Total:    62, Duration: 6 m 32 s` |
| `Ai` 3 (AiMechanic, AiMidgame, AiOpening, AiPlacement, AiPrerequisite) | `Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86, Duration: 7 m 32 s` |
| `Ai` 4 (AiProduction, AiRaidDefence, AiResearch, AiSaturation) | `Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69, Duration: 1 m 45 s` |
| `Ai` 5 (AiThreat, AiVariety, AiWallLine, CycleAi, ReefDefence, SkirmishAi) | `Passed!  - Failed:     0, Passed:    90, Skipped:     0, Total:    90, Duration: 15 m 52 s` |

Total 817 + 33 + 32 + 36 + 163 + 416 = 1497 tests, 0 failed. Earth E5's total was 1486; the difference is the 7 new tests and 4 `AiEarthPlan` tests, which the E5 `Ai` 1 filter did not name (added here).
