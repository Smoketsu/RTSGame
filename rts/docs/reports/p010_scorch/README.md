<!-- rts/docs/reports/p010_scorch/README.md -->
<!-- Short result of the P-010 re-measure of the amended bar FB-6 (specs/fire_faction.md), burn 2, same fire_faction.json settings as reports/fire_fm. Summary only. -->
# P-010: FB-6 re-measure (4 Dec 2026)

Release build, `scorch_burn_damage` 2 (comment line edited). Sweeps: the command of `reports/fire_fm/README.md` with shipped data, and with a scratch copy whose `scorch_units` is `[]`. Fights are deterministic from the settings' base seed; no new seed was used (the AI-cell seed 20261211 is not involved).

| Bar (amended FB-6) | Threshold | Measured | Result |
| --- | --- | --- | --- |
| Mean over all non-mismatched Fire-vs-non-Fire fights at 1500, both seats (228 fights), shipped minus `scorch_units` empty | at least +0.02 | **+0.0282** | pass |
| Same, `fire_ai_mix` subset (38 fights) | at least 0 | **+0.0335** | pass |

For information, FB-6 as originally written (three `fire_ai_mix` pairings, six fights): Skai -0.009, Water +0.030, Earth +0.090, mean +0.037. This matches the proposal's scratch figures (+0.028, +0.034, +0.037).

Not done: the suite run stopped on unexpected pin failures (see `suite_chunks.md`).
