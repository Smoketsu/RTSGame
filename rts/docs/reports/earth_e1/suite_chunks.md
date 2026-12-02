<!-- rts/docs/reports/earth_e1/suite_chunks.md -->
<!-- Totals of the full test suite run in `--filter` chunks on the final code of Earth E1 (commit 81821c9, the last change under rts/src, rts/tests and rts/data; later commits only add documents). Part of rts/docs/reports/earth_e1. -->
# Suite run in chunks (Earth E1, final code)

Command per chunk, from a clean copy of the final tree (`dotnet restore` and `dotnet build rts/RtsGame.sln`: 0 warnings, 0 errors, warnings as errors on): `dotnet test <project> --no-build --filter "<filter>"`. Eleven chunks, four at a time on a shared 4-core machine, so the wall times are longer than a single run. Every chunk exited 0.

| Chunk | Project and filter (all `FullyQualifiedName`) | Total | Passed | Failed | `dotnet test` duration |
| --- | --- | ---: | ---: | ---: | --- |
| c1 | Sim, not `Rts.Sim.Tests.Ai`, not `Rts.Sim.Tests.Harness` | 763 | 763 | 0 | 1 m 20 s |
| h1 | Sim, `Harness.BalanceTests`, `BehaviourTests`, `HarnessBatchTests`, `LadderTests` | 22 | 22 | 0 | 9 m 3 s |
| h2 | Sim, `Harness.FightTests`, `HeldOutTests`, `PredictTests`, `PredictKiteTests`, `PoolTests`, `MeasurementTests` | 67 | 67 | 0 | 44 m 8 s |
| h3 | Sim, the rest of `Rts.Sim.Tests.Harness` (not h1, not h2) | 74 | 74 | 0 | 39 m 49 s |
| c3 | Sim, `SkirmishAiTests`, `FightSimTests`, `AiVarietyTests` | 56 | 56 | 0 | 46 m 9 s |
| c4 | Sim, `AiHarassTests`, `AiPlacementTests` | 20 | 20 | 0 | 19 m 46 s |
| a1 | Sim, `Ai.AiArmyMixTests`, `AiArmyTests`, `AiBudgetTests`, `AiConstructionTests`, `AiEconomyCalcTests`, `AiEconomyTests`, `AiFightTests` | 129 | 129 | 0 | 51 m 20 s |
| a2 | Sim, `Ai.AiIntelTests`, `AiKiteCorrectionTests`, `AiMechanicTests`, `AiMidgameTests`, `AiOpeningTests`, `AiPrerequisiteTests`, `AiProductionTests` | 122 | 122 | 0 | 22 m 45 s |
| a3 | Sim, the rest of `Rts.Sim.Tests.Ai` (not c3, c4, a1, a2) | 114 | 114 | 0 | 22 m 36 s |
| Net | `tests/Net.Tests` (all) | 33 | 33 | 0 | 2 m 53 s |
| Replay | `tests/Replay.Tests` (all) | 30 | 30 | 0 | 1 m 14 s |

Sim total **1367 run, 1367 passed, 0 failed**. `dotnet test --list-tests` lists 1369 Sim tests: the other two are the `[Explicit]` measurement fixtures `AiHarassMeasure` and `AiPlacementMeasure`, which never run with the suite. With Net 33 and Replay 30 the whole suite is 1430 tests run, 1430 passed.

Largest chunk: a1 at 51 m 20 s (inside the hour). New tests in E1: 41, in `EarthDataTests` (9), `IncomingHitHookTests` (10), `AirDamageMultiplierTests` (12), `QueueEntryTests` (7), `FightPredictorTests` (2) and `FightSimTests` (1); the fast chunk c1 went from 725 to 763 (the 38 in the first four classes).

## What the earlier runs found (pre-re-pin tree, same chunking, not the final log)

A run on the tree before the re-pins failed 8 tests in the Ai and Harness chunks and 12 in the fast chunk; all were fixed in the commits listed in `README.md` (hash pins, the data-inventory tests, the `earth` used as a missing faction, the floor-trial count). The final log above is the run after those fixes, on the final code.
