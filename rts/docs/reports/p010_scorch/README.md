<!-- rts/docs/reports/p010_scorch/README.md -->
<!-- Result of P-010 (approved 4 Dec 2026, options A and D): the re-measure of the amended bar FB-6 and the table of every pin that moved, with the evidence that play did not change for the pins without a Fire player. Summary only. -->
# P-010: Scorching burn 1 to 2 (4 Dec 2026)

Release build. `rts/data/tuning/fire.json`: `scorch_burn_damage` 1 to 2, comment line edited (source cites P-010). No code under `rts/src` changed.

## Amended FB-6, measured once

Same sweep command and `fire_faction.json` settings as `reports/fire_fm` (no new seed), shipped data against a scratch copy with `scorch_units` `[]`.

| Bar | Threshold | Measured | Result |
| --- | --- | --- | --- |
| Mean over all non-mismatched Fire-vs-non-Fire fights at 1500, both seats (228 fights), shipped minus `scorch_units` empty | at least +0.02 | +0.0282 | pass |
| Same, `fire_ai_mix` subset (38 fights) | at least 0 | +0.0335 | pass |

For information, FB-6 as originally written (six fights): Skai -0.009, Water +0.030, Earth +0.090, mean +0.037.

## Why every hash moved

The state hash includes a digest of the data files' bytes, comments included. Any edit to `fire.json` (the value or the comment) therefore changes every hash, as at Fire F1. The proposal's "no other pin moves" was wrong; the coordinator decided on 4 Dec to re-pin all of them. `fire_smoke` is `06777f6668e9e46e`, not the proposal's `eef6e8af4af02afd`, because the proposal's run changed the value only and left the comment line as it was.

## Pins moved

Evidence "identical": played with `origin/main` data and with the new data through the harness; the printed record without `state_hash` and `content_digest` (which carries end tick, winner and `play_signature`) and, where `--trace` writes one, the whole trace file are identical. Old hashes reproduced the pins exactly on main data.

| Pin (test) | Old | New | End tick / outcome | Evidence |
| --- | --- | --- | --- | --- |
| smoke (`SingleRunMode_IsUnchanged`) | e91629021ebc2502 | 64841a3e4b66a196 | undecided 599 | harness output without hash lines identical |
| economy_smoke (`Wc22_EconomySmoke`, `HarnessUnitTests`) | 40b4d352b3931f29 | 27e0a3f9f318c6ed | undecided 1499 | same |
| earth_smoke (`E18_EarthSmokeRunsTwiceToOnePinnedHash`) | c61e64bdfb128da5 | c63fae59d1631c21 | undecided 2399 | same |
| ai_vs_ai V2 reference (`AiVsAi_FinalHash_MatchesTheV2Reference`) | 7f0c433e3f8fd4d2 | e1bd6c464d92d206 | winner 1, tick 5850 | same |
| combat_smoke, flood_smoke (not pinned by a test) | e8633a909afc7ea3, 47b36b70853d4ed1 | 0b84de362fb653b7, 32df7a91362bd95d | undecided 399, 599 | same |
| skai_vs_water aggressive_s5 seed 20261026 (`Ai1_PinsAreUnchanged`, `Ai1_SkaiVersusWaterIsUnchanged`, `OldProfiles_...`) | c51cc32a7055cace | 3df2da0079a111cc | slot0, 10557 | record and 123-line trace identical |
| same, aggressive_s3 (`OldProfiles_...`) | 955cb44ecb1fed81 | e54290752258b9d7 | slot0, 7660 | record and trace identical, signature 2e44a78b6f5631eb |
| earth_vs_skai (`A5_4_EarthRegressionPins(0)`, `Ai1_PinsAreUnchanged`) | c7730373cc2139f8 | f148a20c145db52a | 10834 | the pin's end tick and third column (509253faa4c144e6) unchanged |
| earth_vs_water (`A5_4_EarthRegressionPins(1)`, `Ai1_PinsAreUnchanged`) | 8116f98ef958746e | 8433f5d4c0a4f268 | 12934 | same (third column f295310adc06d55e) |
| skai_vs_water game 2, abl_s5_no_h and abl_s5_no_p (`H5_...`, `P6_...`) | 99d44c5bbf5d32af | b2b1f6cba39b73e1 | slot0, 10475 | record and trace identical |
| skai_vs_skai game 3, same profiles | e0737f0183219ba1 | fcb727f03bad9743 | slot0, 9559 | same |
| water_vs_water game 2, same profiles | 37ccb69bfe8ee2ce | 554bdcecb75d85a4 | slot1, 12303 | same |
| skai_vs_skai aggressive_s3 (`S3SelfGame_IsUnchangedByPackagesRAndL`) | 11fd147024eb8106 | 569522ed885cf304 | slot0, 14986 | record and trace identical, signature 4c225c548f969261 |
| water_vs_water abl_s2_blind (`AblationBlind_TracedGame_IsUnchangedByPackageC2`) | 4577ba9fe10a8674 | 2c37be8daede3a2e | slot1, 20401 | record and trace identical, signature f22e5d60d0327a5e |
| `NoSplashFight_HashIsPinned` (decimal) | 5671758511433450875 | 8126462976992256998 | the test's hits, dome hits and kills assertions (before the pin) still pass | no game record exists; by construction, no Fire player |
| `GoldenHash_IsPinned` | 0xb2f9b35a5f476794 | 0x38bbb50346929f71 | no outcome is asserted | no game record exists; by construction, no Fire player |
| **fire_smoke** (`F16_FireSmokeRunsTwiceToOnePinnedHash`, Fire pin) | a74f57dcf9e98b72 | 06777f6668e9e46e | undecided 2399 | Fire pin: play may change; the harness output is also identical here |

No Fire AI game hash is pinned by any test; no Fire AI test failed. The Replay and Net projects pin nothing that moved.

## Not a pure hash move

- `S9_Burn` (`ScorchingTests`) hard-coded a burn of 1 per application. It now follows the shipped value 2: start health 6 (was 5) so the floor of 1 is still reached, events at ticks 20, 40 and 60, damage 2, 2 and 1, remaining health 4, 2 and 1. It asserts the same things (never-lethal floor, attacker `None`, the untouched units).
- `FireDataTests`: three value edits (shipped tuple, F12 range row, unknown-key edit string).

Not checked: `NoSplashFight` and `GoldenHash` have no outcome to compare, so for those two the "play unchanged" claim rests on the construction (the Fire mechanic acts only for Fire players) and on the tick-0 hash already differing; the Unity hash check is the PC session's (see `HANDOFF_UNITY.md`).
