<!-- rts/docs/reports/earth_e4/suite_chunks.md -->
# Earth E4: suite chunks on branch code 963e24e (Release, `dotnet test rts/tests/Sim.Tests --no-build --filter ...`)

| Chunk | Result |
|---|---|
| `AiEarthPlanTests` (AI-1, AI-2 x2, AI-3), Debug | Passed 4 of 4 (14 m 21 s) |
| `Rts.Sim.Tests.Ai` | NOT clean, stopped by the coordinator rule. Failed: AiEconomyCalcTests.EC9 (line count 383, expected 420), AiKiteCorrectionTests.K1 (449, expected 500), AiMidgameTests.MG2 (449, expected 500), AiThreatMapTests.TM15 (383, expected 420), AiOpeningTests.L1_ShippedProfilesParse (inventory: the earth plan has opening earth_standard=1) |
| `Rts.Sim.Tests.Harness` + `Campaign` | NOT clean. Failed: HarnessUnitTests.MedianCap_DeferredWithoutEarthAndFailsWhenExceeded (line 145: the DataEdit renames "earth_vs_water" to "skai_vs_water" and now also hits the new matchups entry, so the cap matchup keeps earth_vs_water and the result stays DEFERRED) |

The remaining chunks were not run: the failures above are not inventory-only, so the work stopped for a decision.
