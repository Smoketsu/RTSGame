<!-- rts/docs/reports/earth_e3/suite_chunks.md -->
<!-- Log of the full test suite for Earth package E3, run in --filter chunks on the final code (commit 8f9356c; nothing under rts/src, rts/tools or rts/tests changed after it, only these report files). Part of rts/docs/reports/earth_e3. -->
# Earth E3: full suite in chunks

Code: branch `review/earth-e3-build`, commit `8f9356c`. `dotnet build rts/RtsGame.sln`: 0 warnings, 0 errors. Run from `rts/`, `--no-build`, the chunks ran at the same time on 4 cores, so the durations are longer than a run alone. The four Sim.Tests filters together list exactly the same 1403 distinct test names as an unfiltered `--list-tests`, so no test is outside a chunk.

| Chunk | Command | Result line |
| --- | --- | --- |
| Sim.Tests, everything outside the `Ai` and `Harness` namespaces | `dotnet test tests/Sim.Tests --no-build --filter "FullyQualifiedName!~Rts.Sim.Tests.Ai.&FullyQualifiedName!~Rts.Sim.Tests.Harness."` | `Passed!  - Failed:     0, Passed:   798, Skipped:     0, Total:   798, Duration: 1 m 29 s` |
| Sim.Tests, `Ai` without the two fight classes | `dotnet test tests/Sim.Tests --no-build --filter "FullyQualifiedName~Rts.Sim.Tests.Ai.&FullyQualifiedName!~FightSimTests&FullyQualifiedName!~FightPredictorTests"` | `Passed!  - Failed:     0, Passed:   405, Skipped:     0, Total:   405, Duration: 2 h 8 m` |
| Sim.Tests, `FightSimTests` and `FightPredictorTests` (hold the `aggressive_s5` and `aggressive_s3` trace pins) | `dotnet test tests/Sim.Tests --no-build --filter "FullyQualifiedName~FightSimTests\|FullyQualifiedName~FightPredictorTests"` | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 13 m 45 s` |
| Sim.Tests, `Harness` namespace | `dotnet test tests/Sim.Tests --no-build --filter "FullyQualifiedName~Rts.Sim.Tests.Harness."` | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163, Duration: 1 h 14 m` |
| Net.Tests | `dotnet test tests/Net.Tests --no-build --filter "FullyQualifiedName~Rts"` | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 2 m 50 s` |
| Replay.Tests | `dotnet test tests/Replay.Tests --no-build --filter "FullyQualifiedName~Rts"` | `Passed!  - Failed:     0, Passed:    31, Skipped:     0, Total:    31, Duration: 1 m 11 s` |

Total: 1466 tests, 0 failed. (The new E3 tests are in the first chunk, except `ARecastMatchReplaysOk`, which is in Replay.Tests.)
