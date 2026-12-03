<!-- rts/docs/reports/earth_e5/suite_chunks.md -->
<!-- Log of the full test suite for Earth package E5, run in --filter chunks, appended as each chunk finishes. Part of rts/docs/reports/earth_e5. -->
# Earth E5: full suite in chunks

Branch `review/earth-e5-build`. Build: 0 warnings, 0 errors. Run from `rts/`, `--no-build`, at most two chunks at a time. Code commit `01364d8`; commits after it change only report files. Chunk 1 first ran before the earth_smoke re-pin (1 failure, `E18_EarthSmokeRunsTwiceToOnePinnedHash`, fixed in `01364d8`); its re-run is below. The Net, Replay, Fight and Harness chunks ran with the same `src` code (the only difference from `01364d8` is the earth_smoke pin value in one test and one doc).

| Chunk | Result line |
| --- | --- |
| Sim.Tests outside `Ai` and `Harness`, first run (before re-pin) | `Failed!  - Failed:     1, Passed:   809, Total:   810` (earth_smoke pin) |
| Sim.Tests outside `Ai` and `Harness`, re-run on `01364d8` | `Passed!  - Failed:     0, Passed:   810, Skipped:     0, Total:   810, Duration: 1 m 23 s` |
| Net.Tests | `Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 2 m 53 s` |
| Replay.Tests | `Passed!  - Failed:     0, Passed:    32, Skipped:     0, Total:    32, Duration: 1 m 15 s` |
| Sim.Tests `FightSimTests` + `FightPredictorTests` (hold the `aggressive_s5` and `aggressive_s3` pins) | `Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 13 m` |
| Sim.Tests `Harness` namespace | `Passed!  - Failed:     0, Passed:   163, Skipped:     0, Total:   163, Duration: 1 h 44 m` |
