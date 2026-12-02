<!-- rts/docs/reports/earth_e2/suite_chunks.md -->
<!-- Totals of the full test suite run in `--filter` chunks on the final code of Earth E2 (commit da040d6, the last change under rts/src, rts/tests and rts/data; later commits only add documents). Part of rts/docs/reports/earth_e2. -->
# Suite run in chunks (Earth E2, final code)

Build before the run: `dotnet build rts/RtsGame.sln --no-restore`, 0 warnings, 0 errors (warnings as errors on). Command per chunk: `dotnet test rts/tests/<project> --no-build --filter "<filter>"` (no filter for Net and Replay), four chunks at a time on a shared machine, so wall times are longer than a single run. Chunks as in `reports/earth_e1/suite_chunks.md`; every chunk exited 0. The filter text of each Sim chunk is the `FullyQualifiedName` list of E1's table.

| Chunk | Project and filter | Result line | Wall time |
| --- | --- | --- | --- |
| c1 | Sim, `FullyQualifiedName!~Rts.Sim.Tests.Ai&FullyQualifiedName!~Rts.Sim.Tests.Harness` | `Passed!  - Failed: 0, Passed: 778, Skipped: 0, Total: 778` | 1 m 16 s |
| h1 | Sim, `Harness.BalanceTests`, `BehaviourTests`, `HarnessBatchTests`, `LadderTests` | `Passed! - Failed: 0, Passed: 22, Total: 22` | 8 m 9 s |
| h2 | Sim, `Harness.FightTests`, `HeldOutTests`, `PredictTests`, `PredictKiteTests`, `PoolTests`, `MeasurementTests` | `Passed! - Failed: 0, Passed: 67, Total: 67` | 44 m 20 s |
| h3 | Sim, the rest of `Rts.Sim.Tests.Harness` | `Passed! - Failed: 0, Passed: 74, Total: 74` | 39 m 24 s |
| c3 | Sim, `SkirmishAiTests`, `FightSimTests`, `AiVarietyTests` | `Passed! - Failed: 0, Passed: 56, Total: 56` | 47 m 39 s |
| c4 | Sim, `AiHarassTests`, `AiPlacementTests` | `Passed! - Failed: 0, Passed: 20, Total: 20` | 19 m 29 s |
| a1 | Sim, `Ai.AiArmyMixTests`, `AiArmyTests`, `AiBudgetTests`, `AiConstructionTests`, `AiEconomyCalcTests`, `AiEconomyTests`, `AiFightTests` | `Passed! - Failed: 0, Passed: 129, Total: 129` | 51 m 30 s |
| a2 | Sim, `Ai.AiIntelTests`, `AiKiteCorrectionTests`, `AiMechanicTests`, `AiMidgameTests`, `AiOpeningTests`, `AiPrerequisiteTests`, `AiProductionTests` | `Passed! - Failed: 0, Passed: 122, Total: 122` | 23 m 0 s |
| a3 | Sim, the rest of `Rts.Sim.Tests.Ai` | `Passed! - Failed: 0, Passed: 114, Total: 114` | 22 m 12 s |
| Net | `tests/Net.Tests` | `Passed! - Failed: 0, Passed: 33, Total: 33` | 2 m 41 s |
| Replay | `tests/Replay.Tests` | `Passed! - Failed: 0, Passed: 30, Total: 30` | 1 m 13 s |

Sim total **1382 run, 1382 passed, 0 failed** (E1: 1367; E2 adds 15 in `Earth/AttunementTests.cs`). With Net 33 and Replay 30: 1445 run, 1445 passed. The two `[Explicit]` measurement fixtures are not run, as before. c3 holds the `aggressive_s5` / `aggressive_s3` trace pins (end ticks 10557 and 7660, unchanged).
