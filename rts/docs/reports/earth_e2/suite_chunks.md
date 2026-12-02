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

## Review fixes S1, S2, N1, N2 (partial re-run)

The table above was run on `da040d6`. The review fixes (read-only `TryGetAttunement` view, comments, the `Entries` test accessor, the coverage test and one more view test) changed `TailoringMechanic.cs` and `AttunementTests.cs` only, with no behaviour or hash change. Full build after the fixes: `dotnet build rts/RtsGame.sln --no-restore`, 0 warnings, 0 errors. Re-run: `dotnet test rts/RtsGame.sln --no-build --filter "FullyQualifiedName~Rts.Sim.Tests.Earth|FullyQualifiedName~Rts.Sim.Tests.Combat|FullyQualifiedName~HashCoverage|FullyQualifiedName~Determinism|FullyQualifiedName~StateHasher|FullyQualifiedName~Cycles|FullyQualifiedName~Factions"`.

| Project | Result line | Duration |
| --- | --- | --- |
| Sim | `Passed!  - Failed: 0, Passed: 320, Skipped: 0, Total: 320` | 10 m 47 s |
| Replay (name match only) | `Passed!  - Failed: 0, Passed: 2, Skipped: 0, Total: 2` | 24 s |

The set includes `E18_EarthSmokeRunsTwiceToOnePinnedHash`: earth_smoke is still `1b85193f94a7d805`. No pin moved. The Ai, Harness, Net and the rest of the Replay tests were not re-run: the fixes touch only the two files named above.
