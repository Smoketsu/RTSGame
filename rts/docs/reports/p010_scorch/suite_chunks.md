<!-- rts/docs/reports/p010_scorch/suite_chunks.md -->
<!-- Log of the P-010 suite run in --filter chunks (Rts.Sim.Tests by namespace); stopped early on unexpected pin failures. -->
# Suite chunks (Release, partial)

Only the fire_smoke pin was updated (06777f6668e9e46e). The failures below are all hash pins: the data content digest covers the bytes of tuning/fire.json, so every pin moves, not only fire_smoke.

| Chunk | Result |
| --- | --- |
| Ai | Failed 10, Passed 516, Skipped 1, Total 527 (35 m 49 s): A5_4_EarthRegressionPins(0), (1), Ai1_SkaiVersusWaterIsUnchanged, Ai1_PinsAreUnchanged, H5_AblationPlaysThePreAiHGame, P6_AblationPlaysThePreAiPGame, S3SelfGame_IsUnchangedByPackagesRAndL, OldProfiles_FixedSeedGamesKeepTheirHash, AblationBlind_TracedGame_IsUnchangedByPackageC2, AiVsAi_FinalHash_MatchesTheV2Reference |
| Campaign | Passed 26 of 26 |
| Combat | Failed 1 (NoSplashFight_HashIsPinned), Passed 107, Total 108 |
| Cycles | Passed 82 of 82 |
| Data | Passed 112 of 112 |
| Earth | Failed 1 (E18_EarthSmokeRunsTwiceToOnePinnedHash), Passed 55, Total 56 |
| Economy | Failed 1 (Wc22_EconomySmoke), Passed 164, Total 165 |
| Factions | Passed 70 of 70 |
| Fire | Failed 1 (S9_Burn), Passed 45, Total 46 |
| Harness onward | not run (the chunk loop hit its 30 minute limit during Harness) |
