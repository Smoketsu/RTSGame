<!-- rts/docs/reports/p009_p011/README.md -->
<!-- Result of P-009 (E-lite plus F towers, one build-order tower per AI opening, kite-aware unit choice) and P-011 (Earth Guardian caster 32 / max 1, Earth openings 70 / 0 / 30), approved 4 Dec 2026 and built as one data change with one re-pin: values applied, every pin that moved with old and new end tick and winner, the evidence that play did not change where it should not have, and the ten sanity games. Summary only. -->
# P-009 and P-011: towers, build-order tower, kite factor, Earth plan (4 Dec 2026)

Release build, .NET 8. Branch `review/p009-p011` from `origin/main` at `5aaec7f`. Tuning comments follow the documentation standard; every changed key cites the proposal as Source.

## Values applied

| What | File | Old | New | Source |
| --- | --- | --- | --- | --- |
| Tower `weapon.damage` | `units/skai/perch_tower.json`, `units/fire/brazier.json` | 7 | 10 | P-009 section 6.6 |
| Tower `weapon.damage` | `units/water/coral_turret.json`, `units/earth/gravity_spire.json` | 6 | 9 | P-009 section 6.6 |
| Tower `weapon.range_tiles` | all four | 7 | 8 | P-009 section 6.3 |
| Tower `max_health` | Perch Tower, Brazier | 300 | 450 | P-009 section 6.3 |
| Tower `max_health` | Coral Turret, Gravity Spire | 320 | 480 | P-009 section 6.3 |
| Tower `build_seconds` | all four | 20 | 15 | P-009 section 6.3 |
| Tower `weapon.structure_damage_multiplier` | all four | absent (1) | 0.25 | P-009 section 6.3 |
| Tower `weapon.air_damage_multiplier` | all four | absent (1) | 2 | P-009 section 6.6 |
| Tower build-order step `{ tower, count 1, at_supply_used 12 }` | `ai/aggressive_s5.json`: each of the four plan `build_order`s and every opening's (18 steps) | none | added after the last step at 12 or below, before the first step above 12 | P-009 section 6.3 |
| `predictor_kite_factor` | Earth, Fire and Water plans of `aggressive_s5` | absent | 0.4 | P-009 option A |
| Earth caster `earth.guardian` `per_army_supply`, `max` | Earth plan abilities | 16, 2 | 32, 1 | P-011 O-1 |
| Earth opening weights standard, guardian line, siege | Earth plan | 40, 30, 30 | 70, 0, 30 | P-011 O-2 |

The proposal and the brief agreed on every tower value. Weight 0 is accepted by the loader. `earth_guardian_line` stays in the file and is never drawn.

Candidate profiles `aggressive_s5_e`, `_kite`, `_mid`, `_s`, `_fp2`, `_rr`: coordinator decision, each is `aggressive_s5` plus its own named difference, so they got the same Earth and Fire edits and the same Skai and Water edits (build-order tower; Water `predictor_kite_factor` 0.4, which `_kite` already had). `abl_s5b_no_b` got the Skai and Water edits only, because `Bq1_OffIsIdentical` asserts it plays the same as `aggressive_s5` on Skai and Water games. The other `abl_*` and older profiles were not edited.

## The one code change

`rts/src/Ai/AiProfile.cs` (coordinator decision): the loader no longer rejects `predictor_kite_factor` under `predictor_model` `sim`. The key is accepted and ignored there (the sim predictor plays the fight out; the factor is only read in the formula branch of `FightPredictor`). The 0 to 1 range check and the `use_predictor_mix` and `use_unit_control` requirements are unchanged. This lets one plan block be shared by `aggressive_s5_fp2` (sim model) and the formula profiles, which `FightSimTests.Profiles_ParseModelsAndRanges` and `AiEarthAbilityTests.A2_7` require. New test `K1_SimModelAcceptsAndIgnoresTheKey` (parses under sim, 1.5 still rejected, predictor mix identical with the key at 0.4 and at 1); `K1_LoaderErrors` lost its `sim` edit.

## Why every hash moved

The state hash holds a digest of the data bytes, comments included, so any data edit moves every hash (as in P-010). `economy_smoke` is `45623cf69a85f8c0`, not P-009's scratch `df5e16000a78112a`: that run changed values only and left the comment lines as they were.

## Pins, class (a): no tower, no AI, play must not change (hash only)

Evidence "identical": each script played through the harness with `origin/main` data (the old hashes reproduced the pins exactly) and with the new data; the printed output with every 16-digit hash replaced is identical, including the end tick and outcome line.

| Pin (test) | Old | New | End tick / outcome |
| --- | --- | --- | --- |
| smoke (`SingleRunMode_IsUnchanged`) | 64841a3e4b66a196 | cfd57e23fa35ba91 | undecided 599 |
| earth_smoke (`E18_EarthSmokeRunsTwiceToOnePinnedHash`) | c63fae59d1631c21 | 60991fa32d2ed032 | undecided 2399 |
| fire_smoke (`F16_FireSmokeRunsTwiceToOnePinnedHash`) | 06777f6668e9e46e | 30d3169524cf5609 | undecided 2399 |
| combat_smoke, flood_smoke (no test pins them) | 0b84de362fb653b7, 32df7a91362bd95d | cadb0b906eb7e1bc, b27194f5e4db9c2a | undecided 399, 599 |
| ai_vs_ai V2 reference (`AiVsAi_FinalHash_MatchesTheV2Reference`) | e1bd6c464d92d206 | e9743f633aed49b5 | winner 1, tick 5850 (output identical, 296 lines) |
| `NoSplashFight_HashIsPinned`, `GoldenHash_IsPinned` | unchanged | unchanged | these did not move: they do not read the shipped data (no failure in the first full run) |

## Pins, class (b): play expected to change

| Pin (test) | Old | New | Old end tick / winner | New end tick / winner |
| --- | --- | --- | --- | --- |
| economy_smoke (`Wc22_EconomySmoke`, `HarnessUnitTests`) | 27e0a3f9f318c6ed | 45623cf69a85f8c0 | undecided 1499 | undecided 1499 (the script builds a tower; the printed output is identical apart from hashes, so the change is not visible beyond the hash) |
| earth_vs_skai, `aggressive_s5` both sides, raw seed 20261026, 2400 s (`A5_4_EarthRegressionPins(0)`, `Ai1_PinsAreUnchanged`) | f148a20c145db52a, signature 509253faa4c144e6 | a44f96a1a0ddb9a0, signature af4d8754d77f1ded | slot 1 (Skai), 10834 | slot 1 (Skai), 8745 |
| earth_vs_water, same (`A5_4_EarthRegressionPins(1)`, `Ai1_PinsAreUnchanged`) | 8433f5d4c0a4f268, signature f295310adc06d55e | a317eeb2a5bca676, signature 14d911ca277b4c7e | slot 1 (Water), 12934 | slot 1 (Water), 10599 |
| skai_vs_water, `aggressive_s5` both sides, harness seed 20261026, 600 s (`Ai1_PinsAreUnchanged`, `Ai1_SkaiVersusWaterIsUnchanged`, `OldProfiles_..._aggressive_s5`) | 3df2da0079a111cc, signature 0c6dae6e6499f0cd | a2260ccbbb1bb473, signature 690c6aa585cdec1a | slot 0 (Skai), 10557 | undecided at 11999 (the 600 s limit) |
| `FightPredictorTests.C5_WindrunnersAgainstTurret` (arithmetic, no game) | A kills B 21.33 s, B kills A 39.14 s, advantage 1.8348, A wins | 32 s, 25.52 s, 0.7976, A loses | | |

## Pins, class (c): "is unchanged by package X" tests

Profiles not edited (old profiles, ablation copies): only the tower values changed their play, because rule SD still builds towers after a raid. Evidence: the same game played with `origin/main` data and new data through the harness (old hashes reproduced exactly).

| Pin (test) | Old | New | Old end tick / winner | New end tick / winner |
| --- | --- | --- | --- | --- |
| `aggressive_s3`, skai_vs_water seed 20261026, 600 s (`OldProfiles_FixedSeedGamesKeepTheirHash`) | e54290752258b9d7, signature 2e44a78b6f5631eb | 5a5cf0d9b18fa865, signature b66f1d627cc88fcb | slot 0, 7660 | slot 0, 11821 |
| `aggressive_s3`, skai_vs_skai seed 20261117 game 0 (`S3SelfGame_IsUnchangedByPackagesRAndL`) | 569522ed885cf304, signature 4c225c548f969261 | 58bec521e0fc27c8, signature 732312b2e8ad5d86 | slot 0, 14986 | slot 0, 15972 |
| `abl_s5_no_h` and `abl_s5_no_p`, skai_vs_water game 2 (`H5_...`, `P6_...`) | b2b1f6cba39b73e1 | ae1782e06d863704 | slot 0, 10475 | slot 0, 11208 |
| same profiles, skai_vs_skai game 3 | fcb727f03bad9743 | 3f4582b9b8a79cc9 | slot 0, 9559 | slot 0, 15900 |
| same profiles, water_vs_water game 2 | 554bdcecb75d85a4 | 7191e9face0770d2 | slot 1, 12303 | slot 1, 12167 |
| `abl_s2_blind`, water_vs_water seed 20261117 game 0 (`AblationBlind_TracedGame_IsUnchangedByPackageC2`) | 2c37be8daede3a2e | 9ff4cac7701551a1 | slot 1, 20401 | slot 1, 20401 (play signature f22e5d60d0327a5e unchanged: hash only) |

The tests that assert two things equal each other were not changed: `Bq1_OffIsIdentical` (after `abl_s5b_no_b` followed `aggressive_s5`, see above), `K1_CandidateSkaiIsTheBaselineSkai` and the `fp2` "differs only in id and predictor_model" check pass untouched once the candidates follow.

## Tests edited (not pins)

Every edit follows a changed number; no assertion was loosened.

- `AirDamageMultiplierTests.E19_ShippedWeaponsLoadWithOne`, `StructureMultiplierTests.B6_Default`: the four towers expected at 2 and 0.25.
- `FireDataTests.F14_BrazierHitsAirborneRoc`: 7 x 0.75 to 10 x 0.75 x 2 (15).
- `FightPredictorTests.C5_WindrunnersAgainstTurret`: new predictor numbers (table above). The winner flips because the tower now out-trades four Windrunners: that is the arithmetic of the new tower, not a behaviour change of the predictor.
- `AiEarthAbilityTests`: caster 32 and 1 (`A2_7`), weights 70 / 0 / 30 and the three build orders with the tower (`A5_1`), the "each opening drawn" check now lists the openings with weight above 0 (P-011 said this edit is expected), `RecastProfile` helper (`"max": 1` replaces `"max": 2`, kite factor off with the predictor mix).
- `AiFirePlanTests.Ai7_OpeningsLoadAndAreDrawn`, `AiOpeningTests.L1_ShippedProfilesParse`: build orders with the tower, Earth weights.
- `AiThreatHarassTests`, `AiThreatSafetyTests` (profile helpers that switch `use_predictor_mix` off) and `AiMidgameTests.MG3_LoaderErrors`: the helper also switches the plans' `predictor_kite_factor` off (the loader requires the predictor mix for it), so the test still reaches the rule it checks.
- `AiKiteCorrectionTests`: `K1_OldProfilesAreOff` (the seven profiles that carry the key hold 0.4 in Earth, Fire and Water and 1 in Skai; `abl_s5b_no_b` holds 0.4 in Water only; every other profile still holds 1), `K1_ProfileParsesAndDiffersOnlyInTheKey` (adds the new facts; the candidate now equals `aggressive_s5` apart from id and `$doc`, kept for its history), `K1_WaterGameDiffers` (the baseline and candidate games are now the same game, so the hashes are asserted equal; before the kite made them differ), `K1_LoaderErrors`, new `K1_SimModelAcceptsAndIgnoresTheKey`.

## Ten sanity games (information only, no tuning)

`prototype_1v1`, `aggressive_s5` on both sides, seed 20261026, 2400 s, command as in `reports/fire_fp/README.md`. Towers by 300 s is the largest number of towers (complete or under construction) in any 30 s sample line up to 300 s, per slot; a tower destroyed between two sample lines is not counted. Rejections are summed over the trace's `rejected=` column.

| Game | Winner | End tick | Towers by 300 s slot 0 / slot 1 | Rejected |
| --- | --- | --- | --- | --- |
| earth_vs_earth | slot 0 (earth) | 18228 | 2 / 2 | 1 tile_blocked |
| earth_vs_fire | slot 0 (earth) | 10959 | 2 / 3 | none |
| earth_vs_skai | slot 1 (skai) | 13513 | 2 / 2 | none |
| earth_vs_water | slot 1 (water) | 12905 | 1 / 2 | 1 tile_blocked |
| fire_vs_fire | slot 0 (fire) | 12608 | 2 / 2 | none |
| fire_vs_skai | slot 1 (skai) | 13046 | 1 / 2 | none |
| fire_vs_water | slot 0 (fire) | 9814 | 1 / 2 | none |
| skai_vs_skai | slot 1 (skai) | 8796 | 1 / 2 | none |
| skai_vs_water | slot 1 (water) | 15304 | 3 / 3 | 2 tile_blocked |
| water_vs_water | slot 0 (water) | 10096 | 2 / 1 | none |

All ten games were decided before the 48000-tick limit and every rejection is `tile_blocked` or `tile_occupied` placement, so the pass rule holds. For information: Water beat Skai (slot 1, tick 15304) in `skai_vs_water`, where Water won 0 of 72 in every committed run (P-009 section 1). One game each, not a cell: no claim about balance.

## Not checked

- No 72-game cell and none of the P-009 section 9 bars (PE-1 to PE-3, PF-1, PF-2) or the P-011 section 5 bars were measured; those are the re-measure.
- The Unity hash check for every script is the PC session's (`HANDOFF_UNITY.md` now says so).
- economy_smoke's tower is not visible in the printed output; its hash move is explained by the data digest and the tower values together, not separated.
- The fight tool kite control (P-009 option A's companion) and O-3, O-4, O-5, O-6, O-7, O-8 of P-011 are not built.
