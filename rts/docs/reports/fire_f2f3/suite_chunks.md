<!-- rts/docs/reports/fire_f2f3/suite_chunks.md -->
<!-- Log of the full test suite for Fire packages F2 and F3, run in --filter chunks (split as rts/docs/reports/fire_f1/suite_chunks.md). Part of rts/docs/reports/fire_f2f3. -->
# Fire F2 and F3: full suite in chunks

Branch `review/fire-f2f3` (F1, then `origin/main` merged in, then F2 and F3, then `origin/main` merged again). Build: `dotnet build rts/RtsGame.sln -c Release`, 0 warnings, 0 errors. Run from `rts/`, `dotnet test tests/<project> -c Release --no-build`, two chunks at a time, on the final code. Every chunk passed on its only run.

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai`, `Harness`, `FightSimTests`, `FightPredictorTests` (includes `ScorchingTests`, `BurnoutTests`, `FireDataTests`) | `Passed!  - Failed:     0, Passed:   863, Skipped:     0, Total:   863, Duration: 44 s` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 46 s` |
| Replay.Tests (includes `BurnoutReplayTests`) | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 24 s` |
| Sim.Tests `FightSimTests` + `FightPredictorTests` (trace pins) | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 3 m 35 s` |
| Sim.Tests `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163, Duration: 41 m 26 s` |
| Sim.Tests `Ai` 1 (AiArmy, AiBudget, AiConstruction, AiEconomy) | `Passed!  - Failed:     0, Passed:   105, Skipped:     0, Total:   105, Duration: 13 m 36 s` |
| Sim.Tests `Ai` 2 (AiEarth, AiFight, AiHarass, AiIntel, AiKite) | `Passed!  - Failed:     0, Passed:    74, Skipped:     0, Total:    74, Duration: 12 m 44 s` |
| Sim.Tests `Ai` 3 (AiMechanic, AiMidgame, AiOpening, AiPlacement, AiPrerequisite) | `Passed!  - Failed:     0, Passed:    86, Skipped:     0, Total:    86, Duration: 8 m 6 s` |
| Sim.Tests `Ai` 4 (AiProduction, AiRaidDefence, AiResearch, AiSaturation) | `Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69, Duration: 1 m 40 s` |
| Sim.Tests `Ai` 5 (AiThreat, AiVariety, AiWallLine, CycleAi, ReefDefence, SkirmishAi) | `Passed!  - Failed:     0, Passed:    90, Skipped:     0, Total:    90, Duration: 13 m 12 s` |
| Sim.Tests `Ai` rest (every `Ai` class the five filters above do not name; new on main: ability-plan tests) | `Passed!  - Failed:     0, Passed:    63, Skipped:     0, Total:    63, Duration: 3 m 40 s` |

Total: 863 + 33 + 33 + 36 + 163 + 105 + 74 + 86 + 69 + 90 + 63 = 1615 tests, 0 failed. The "Ai rest" chunk is extra to F1's list, because main's AI-abilities work added `Ai` classes that none of the five filters name.
