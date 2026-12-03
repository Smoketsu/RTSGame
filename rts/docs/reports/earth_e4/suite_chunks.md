<!-- rts/docs/reports/earth_e4/suite_chunks.md -->
# Earth E4: suite chunks on branch code 963e24e (Release, `dotnet test rts/tests/Sim.Tests --no-build --filter ...`)

| Chunk | Result |
|---|---|
| `AiEarthPlanTests` (AI-1, AI-2 x2, AI-3), Debug | Passed 4 of 4 (14 m 21 s) |
| `Rts.Sim.Tests.Ai` | NOT clean, stopped by the coordinator rule. Failed: AiEconomyCalcTests.EC9 (line count 383, expected 420), AiKiteCorrectionTests.K1 (449, expected 500), AiMidgameTests.MG2 (449, expected 500), AiThreatMapTests.TM15 (383, expected 420), AiOpeningTests.L1_ShippedProfilesParse (inventory: the earth plan has opening earth_standard=1) |
| `Rts.Sim.Tests.Harness` + `Campaign` | NOT clean. Failed: HarnessUnitTests.MedianCap_DeferredWithoutEarthAndFailsWhenExceeded (line 145: the DataEdit renames "earth_vs_water" to "skai_vs_water" and now also hits the new matchups entry, so the cap matchup keeps earth_vs_water and the result stays DEFERRED) |

The remaining chunks were not run: the failures above are not inventory-only, so the work stopped for a decision.

## Round 2 (coordinator decisions applied: earth plan block added to aggressive_s5_e, _kite, _mid, _s, _fp2, _rr; L1 and Loader inventory extended; median-cap data edit narrowed)

| Chunk | Result |
|---|---|
| Six first-round failures (EC9, K1, MG2, TM15, L1, MedianCap) | Passed 17 of 17 (filter by name) |
| `Rts.Sim.Tests.Ai` before fp2/rr edit | Failed 3 of 445: FightSimTests.Profiles_ParseModelsAndRanges and ReefDefenceProfileTests.Rr1 (candidate line counts: add earth block to _fp2 and _rr), SkirmishAiTests.Loader_RoutesAiFolder (faction count 2 expected, 3 found: inventory) |
| `Harness` + `Campaign` before fp2/rr edit | Passed 189 of 189 |
| The 3 failures after fix (filter by name) | Passed 6 of 6 |

## Round 3, final code (Release, `--no-build`)

| Chunk | Result |
|---|---|
| `Rts.Sim.Tests.Ai` | Passed 445 of 445 (34 m 57 s) |
| `Rts.Sim.Tests.Harness.` + `Campaign` | Passed 189 of 189 (30 m 57 s) |
| Rest of Rts.Sim.Tests (everything else, includes the pin tests for aggressive_s3, smoke, economy_smoke and earth_smoke) | Passed 772 of 772 |
| Rts.Net.Tests | Passed 33 of 33 |
| Rts.Replay.Tests | Passed 31 of 31 |

Total 1470 passed, 0 failed, 0 build warnings.
