<!-- rts/docs/reports/fight_kite/suite_chunks.md: full test suite of branch review/fight-kite (origin/main 5aaec7f plus the kite control) run in --filter chunks, Release; summaries only. -->
# Suite chunks (4 Dec 2026)

Build: `dotnet build rts/RtsGame.sln -c Release`, 0 warnings, 0 errors. Each chunk: `dotnet test rts/tests/Sim.Tests -c Release --no-build --filter "<filter>"` (namespace filters `FullyQualifiedName~Rts.Sim.Tests.<ns>`; the root chunk excludes every sub-namespace with `!~`). The Harness and Ai chunks ran slowly because the machine was shared (load 8 to 14 on 4 cores).

| Chunk | Result |
| --- | --- |
| Harness (includes the 4 new `FightKiteTests`) | Passed 167 of 167, 32 m 33 s |
| Ai | Passed 526, skipped 1, total 527, 39 m 10 s |
| Campaign + Combat + Cycles + Data | Passed 328 of 328, 13 s |
| Earth + Economy + Factions + Fire + Statuses + Terrain + Units + Vision | Passed 422 of 422, 26 s |
| Root namespace (`Rts.Sim.Tests`) | Passed 113 of 113, 1 s |
| `Rts.Net.Tests` (whole project) | Passed 33 of 33, 32 s |
| `Rts.Replay.Tests` (whole project) | Passed 33 of 33, 16 s |

Sim.Tests total 1556 passed, 0 failed, 1 skipped (the skip is in the Ai chunk, not new); Net and Replay add 66. No existing pin moved. A single `dotnet test rts/RtsGame.sln` was not run (chunks only, as asked).
