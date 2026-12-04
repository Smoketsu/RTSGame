<!-- rts/docs/reports/p009_p011/suite_chunks.md -->
<!-- Log of the full test suite for P-009 and P-011 in `--filter` chunks, Release, .NET 8, run in the background (four chunks in parallel on 4 cores). Summary lines quoted from the runner. -->
# Suite chunks (4 Dec 2026)

Command per chunk: `dotnet test <project> -c Release --no-build [--filter <f>]`, after `dotnet build rts/RtsGame.sln -c Release` (0 errors, 0 warnings).

| Chunk | Filter | Summary line |
| --- | --- | --- |
| Sim.Tests, not Ai | `FullyQualifiedName!~Rts.Sim.Tests.Ai` | `Passed!  - Failed:     0, Passed:  1026, Skipped:     0, Total:  1026, Duration: 25 m 23 s` |
| Sim.Tests, Ai | `FullyQualifiedName~Rts.Sim.Tests.Ai` | `Failed!  - Failed:     1, Passed:   526, Skipped:     0, Total:   527, Duration: 43 m 13 s` (the one failure: `K1_OldProfilesAreOff`, a test not yet updated for the Water plan of `abl_s5b_no_b`) |
| Net.Tests | (all) | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 1 m 5 s` |
| Replay.Tests | (all) | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 42 s` |
| Re-run after the `K1_OldProfilesAreOff` fix (test file only, no data change) | `FullyQualifiedName~AiKiteCorrectionTests` | `Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, Duration: 1 m 39 s` |

Total: 1026 + 527 + 33 + 33 = 1619 tests; all pass (526 in the Ai run above, the failing one in the re-run). The first full run, before the pins were updated, had 7 failures outside Ai and 44 in Ai; those are the edits listed in `README.md`.
