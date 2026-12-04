<!-- rts/docs/reports/p010_scorch/suite_chunks.md -->
<!-- Log of the P-010 suite run in --filter chunks (Rts.Sim.Tests by namespace, the Ai namespace split in two, then Replay and Net whole). Release build, 0 warnings. -->
# Suite chunks (Release, after the re-pins)

First full run of Rts.Sim.Tests before the re-pins: Failed 16, Passed 1536, Skipped 1, Total 1553 (all hash pins plus S9_Burn). The table is the run after the re-pins. The Ai_other chunk ran before the last pin (`OldProfiles_FixedSeedGamesKeepTheirHash`, second assert) was fixed; it is shown with its failure and the one-test re-run.

| Chunk (filter) | Result |
| --- | --- |
| Ai_Ai (`Rts.Sim.Tests.Ai.Ai*` classes) | Passed 456, Skipped 1 (the long-standing skip), Total 457 (36 m 23 s) |
| Ai_other (remaining Ai classes) | Passed 69, Failed 1, Total 70: `OldProfiles_FixedSeedGamesKeepTheirHash` (aggressive_s3 pin); after the re-pin the test alone: Passed 1 of 1 |
| Campaign | Passed 26 of 26 |
| Combat | Passed 108 of 108 |
| Cycles | Passed 82 of 82 |
| Data | Passed 112 of 112 |
| Earth | Passed 56 of 56 |
| Economy | Passed 165 of 165 |
| Factions | Passed 70 of 70 |
| Fire | Passed 46 of 46 |
| Harness | Passed 163 of 163 (24 m) |
| Statuses | Passed 30 of 30 |
| Terrain | Passed 10 of 10 |
| Units | Passed 24 of 24 |
| Vision | Passed 21 of 21 |
| Root namespace (`Rts.Sim.Tests` classes, all other namespaces excluded) | Passed 113 of 113 |
| Rts.Sim.Tests total | 1553 tests: 1552 passed, 1 skipped, 0 failed |
| Rts.Replay.Tests (whole project) | Passed 33 of 33 |
| Rts.Net.Tests (whole project) | Passed 33 of 33 |
