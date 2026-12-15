<!-- rts/docs/reports/water_strength_2/README.md -->
<!-- P-013 options A (anti-air Water plan in the AI profile family) and C (water_unit_dry_speed_multiplier 0.85 to 1.0): what was built, every profile edited, every re-pin, the full suite, the section 4 re-measure on base seed 6428197350846 with its bars, information rows, and what was not checked. Branch review/p013-water. -->
# P-013 options A and C: build and re-measure (14 to 15 Dec 2026)

Built on branch `review/p013-water` from `origin/main` `8e830d1`, then merged with `origin/main` `a9d4e76` (rxdb profile; fast-forward) and `dd19b49` (merge commit `84d90a3`). Developer's approval: 14 Dec 2026 for A and C. **Nothing in `rts/src` was changed.** Every bar, cell, seed and arm of proposal section 4 was fixed before the first game; no number was changed after a result.

## Result in one paragraph

With A + C built, `aggressive_s5` in both slots on `prototype_1v1`: **Water wins 31 of 72 against Fire (bar 12: pass; control 7)**, **Earth wins 34 of 72 against Water (bar 47 to 60: below the floor, so this is the conflict the proposal names in question 3, not a pass; control 47)**, Water wins 4 of 72 against Skai (control 3), the Water mirror gives slot 0 13 of 24 (pass), the six collateral cells differ from the control only in the state hash (0 of 144 games differ in result, end tick or play signature), and median Spoutlings per Water slot-game in `fire_vs_water` are 33 against 27 (ratio 1.222, bar 1.2: pass). Full suite: Net 33 and Replay 33 pass; Sim 1625 tests in the last full run: 1617 passed, 1 skipped, 7 red, of which one new hash pin was re-pinned and re-run green afterwards, leaving **6 red** (listed below, deliberately not re-pinned).

## 1. What was built

### Option A (commit `4fc9fb9`, follow-up `2b2be52`): data only, no content digest or scripted pin moved

The edit is exactly what `rts/docs/reports/water_strength/make_variants.py aa` writes (the script's `edit_profile(path, "aa")` was called on each file; script and proposal prose agree): the Water plan composition and the compositions of its four openings become Spoutling 40, Leviathan 20, Shellback 20, Pummeler (`water.grasper`) 10, Reef Runner 10; `"min_anti_air_share": 0.4` before `predictor_kite_factor`; `{ "structure": "water.reef_workshop", "count": 1, "at_supply_used": 16 }` as the last step of the four Water build orders that lacked it (the plan's own, `water_standard`, `water_grasper_pressure`, `water_fast_expand`; `water_leviathan_tech` already builds one). Added: a comment line above each changed composition and each new step, and above the new key (source "P-013 option A; placeholder"). The helpers are in `scripts/apply_a.py` and `scripts/apply_any.py`.

Proof that A alone moved no hash: harness `--script` on the A-only tree gave smoke `433a4c0c38556d50`, economy_smoke `86fb867f29d4bdb9`, earth_smoke `7346a883211d532f`, fire_smoke `bf332a6ec5ee029e` (all unchanged), and a game record on that tree carries `content_digest` `c659d87052519dd5` (unchanged).

**Profiles edited (15 files), all in `rts/data/ai`:**

| Profile | Why |
| --- | --- |
| `aggressive_s5` | the target |
| `aggressive_s5_rxdd` | the Standard difficulty (developer's instruction) |
| `aggressive_s5_rxdb` | new on main; BS-6 requires it to equal `rxdd` apart from id, `skirmish_difficulty` and its key (coordinator's instruction) |
| `aggressive_s5_dd`, `_rx`, `_rxr`, `_rs` | DD-6, RX-9, RSW-7 require equality with `aggressive_s5` outside named keys |
| `aggressive_s5_mid` | MG2 (equal outside two keys) |
| `aggressive_s5_kite` | K-tests (equal outside named keys) |
| `aggressive_s5_e`, `_fp2`, `_s` | line-by-line equality tests (AiEconomyCalc, FightSim, AiThreatMap) and the P-009 carrying lists |
| `aggressive_s5_rr` | `ReefDefenceProfileTests` compare it to `aggressive_s5` (its Reef Runner 30 was already in `aggressive_s5` since 25 Nov, so it now carries the same Water plan; see red tests) |
| `abl_s5b_no_b` | BQ-1 requires it to play as `aggressive_s5`; its Water plan was identical to the old one |
| `abl_s5_no_h` | paired-ladder test P-2 requires pairing `full` with `aggressive_s5` (same active units in every composition). **Partial edit**: this old ablation has no `predictor_kite_factor` key, so `min_anti_air_share` was NOT added; the composition and Reef Workshop steps were |

**Left alone, with the reason:** `aggressive_s5_b`, `_m`, `_pd`, `_r` and `abl_s5_no_e`, `abl_s5_no_p`, `abl_s5_p1_only`, `abl_s5_p2_only`, `abl_s2_*`, `aggressive`, `_s1` to `_s4r`, `defensive`, `rt_*`: their Water plans already differ from `aggressive_s5` (no tower steps, older compositions, support units), no test requires them to equal it (the pairing and equality tests that name them passed unchanged), and the proposal says Water plan of `aggressive_s5` only. `abl_s5_no_p`, `_p1_only`, `_p2_only` are used as the pre-change ablation of AI-P: editing them would change what their tests pin.

### Option C (commit `da532fa`)

`water_unit_dry_speed_multiplier` 0.85 to 1.0 in `rts/data/tuning/terrain.json` (comment updated: source P-013 option C, developer's decision 14 Dec 2026; unit and range kept). `FightSimTests.DrySpeed_WaterLayerUnitsOnDryLane` asserted the shipped 0.85 and compared against an edited 1.0; it now asserts the shipped 1.0 and compares against an edited 0.85 (same property: a water unit on a dry lane is slower with a factor below 1; the ground-unit control is unchanged).

## 2. Re-pins (file, test, old, new)

All in `rts/tests/Sim.Tests`; each carries a comment line. "A" = step 1 (play of games with a Water seat and an edited profile moved; no hash through the digest). "C" = step 2 (content digest moved).

| Step | File | Test or constant | Old | New |
| --- | --- | --- | --- | --- |
| A | Ai/AiEarthPlanTests.cs, Ai/AiFirePlanTests.cs, Ai/FightSimTests.cs | `Ai1_SkaiVersusWaterIsUnchanged`, `Ai1_PinsAreUnchanged`, `OldProfiles_FixedSeedGamesKeepTheirHash` (`aggressive_s5` skai_vs_water, end tick 11999 undecided) | `5496ab1eb595e234` | `8a2a090042ee06e9` |
| A | Ai/AiEarthAbilityTests.cs `A5_4_EarthRegressionPins(1)`, Ai/AiFirePlanTests.cs | earth_vs_water (seed 20261026) | `8e4d9ba818b07215/10599/14d911ca277b4c7e` | `0bb319791dc2ef56/13143/95bd9c2914655879` |
| A | Ai/AiProductionTests.cs | `PinnedS5Hash` (Dd7, Bs7) | `5865c21561f4eb86` | `687f86d4549cb2c8` |
| A | Ai/AiHarassTests.cs | `H5_AblationPlaysThePreAiHGame` skai_vs_water game 2; water_vs_water game 2 (skai_vs_skai unchanged) | `0xf9dc313c77463707`; `0x6767fc9ede770a85` | `0xe6218f5556b0b55b`; `0x96cba3ae94eee0c9` |
| C | Economy/WorkerConstructionTests.cs, Harness/HarnessUnitTests.cs | economy_smoke `STATE_HASH` | `86fb867f29d4bdb9` | `bec8d34ecb4b1776` |
| C | Harness/HarnessUnitTests.cs | smoke | `433a4c0c38556d50` | `76a74cdd2ab974bc` |
| C | Earth/EarthDataTests.cs | earth_smoke | `7346a883211d532f` | `a09b4c73af0fee04` |
| C | Fire/FireDataTests.cs | fire_smoke | `bf332a6ec5ee029e` | `bc8b8492b31711f9` |
| C | Ai/SkirmishAiTests.cs | `V2ReferenceHash` (ai_vs_ai) and its OUTCOME line (winner 1 unchanged; Water seat) | `0x7db0f85b44f92fd8`, tick 5850 | `0x2cf1011fa56a016a`, tick 5544 |
| C | DeterminismTests.cs | `GoldenFinalHash` | `0xa159b4f9c4b0733e` | `0x97117b2220946294` |
| C | Combat/NoSplashFightTests.cs | `NoSplashFight_HashIsPinned` | `11038480240885674165` | `3324376617294658585` |
| C | Ai/AiEarthAbilityTests.cs, Ai/AiFirePlanTests.cs | `A5_4` earth_vs_skai (hash only, no Water unit) | `fe9bf0bf02c46851/8745/af4d8754d77f1ded` | `6b7c009e2725c34d/8745/af4d8754d77f1ded` |
| C | same | `A5_4` earth_vs_water | `0bb319791dc2ef56/13143/95bd9c2914655879` | `08955ee3d8b750db/14641/12c42fee98758c8f` |
| C | Ai/AiEarthPlanTests.cs, AiFirePlanTests.cs, FightSimTests.cs | the three `aggressive_s5` skai_vs_water pins | `8a2a090042ee06e9` | `5cacb586ead38599` (end tick 11999 kept; play signature moved to `084f37e7d327a8ec`) |
| C | Ai/FightSimTests.cs | `OldProfiles_...` `aggressive_s3` skai_vs_water | slot0 11821, `132697f1abcc66f0` | slot0 11400, `eca18400b54fc7a2` |
| C | Ai/AiProductionTests.cs | `PinnedS5Hash` | `687f86d4549cb2c8` | `a46ae9d2b741b04f` |
| C | Ai/AiVarietyTests.cs | `S3SelfTraceHash` (skai_vs_skai, hash only) | `08699d953ce45769` | `014c921782027b35` |
| C | Ai/SkirmishAiTests.cs | `BlindTraceEndTick` / `BlindTraceHash` (abl_s2_blind water_vs_water; winner slot 1 kept) | 20401, `824f355434ab8190` | 17469, `b41abd9126c63816` |
| C | Ai/AiHarassTests.cs | H5: skai_vs_water, skai_vs_skai (hash only), water_vs_water | `0xe6218f5556b0b55b`, `0x7863a658f9f65dc4`, `0x96cba3ae94eee0c9` | `0xa3dea1481250cb64`, `0xe95ec0865b145828`, `0x4eadafb63fb9980a` |
| C | Ai/AiPlacementTests.cs | P6 (same three games, `abl_s5_no_p`) | `0xf9dc313c77463707`, `0x7863a658f9f65dc4`, `0x6767fc9ede770a85` | `0xb653197149822f4f`, `0xe95ec0865b145828`, `0x393b77a8b724eade` |
| C | Harness/RaidTraceTests.cs `RefusalObservation_ChangesNoCommand`; Harness/RaidObservationTests.cs `ObservationOn_KeepsThePinnedFullGameHash` (new on main, commit after the merge) | `response_worker_raid_skai` full game (aggressive_s5, seed 2316436243785421356) | `0xb400666c894e6aa2` | `0x03a0a39638bce9e6` |

Step 1 found no pin moving in a game without a Water seat (the Ai-namespace run of the A-only tree: 7 red, all Water games or the two `rr` structure tests below; the non-Ai groups: only the pairing test, fixed by editing `abl_s5_no_h`). In step 2 every game without a Water unit moved by hash only (end tick, result and play signature equal: `earth_vs_skai`, `skai_vs_skai`, the six collateral cells).

## 3. Tests that are red and NOT re-pinned (findings for the developer)

Final full suite on the merged tree (`dotnet test rts/RtsGame.sln -c Release`, 1 h 19 m for Sim): **Rts.Net.Tests 33 passed; Rts.Replay.Tests 33 passed; Rts.Sim.Tests 1625 total: 1617 passed, 1 skipped, 7 failed** at that run. The 7th, `ObservationOn_KeepsThePinnedFullGameHash` (new on main), was a hash pin of the same game as `RefusalObservation_...`; it was re-pinned afterwards and the 15 tests of `RaidObservationTests`, `RefusalObservation` re-run green (the full suite was not repeated for that one test). **Six remain red:**

| Test | Failure | Why it is not re-pinned |
| --- | --- | --- |
| `Rr1_OpeningsStayDistinct` | all five Water compositions are equal | A as specified (the script's `aa`) gives every Water opening the same composition; the test's rule is "no two openings share a composition". A cannot be built without this. |
| `Rr1_ParsesAndDiffersOnlyInWaterReefWeights` | expects the candidate `aggressive_s5_rr` to hold Reef Runner 30 = baseline + 30 | `aggressive_s5` has held 30 since 25 Nov and `rr` equalled it; A sets the Water plan's Reef Runner weight back to 10 in both, so the candidate has no difference left. Either the candidate is retired or the test's expectation changes: your decision. (Setting `rr` to 30 would instead fail `Rr1_WaterTrainsReefRunnersBeyondTheScout`, measured 16 against 13 trained.) |
| `KnownCase_BrinecastersBeatPummelers` | `flat/1500/water.ink_lobber/water.grasper` (Brinecaster seat 0) is now won by the Pummelers (seat 1, 0.002 left); was Brinecaster 0.285 left. The swapped seating still goes to the Brinecasters (0.345 against 0.350 left before) | A design assertion (blast beats Pummeler on flat ground). With C a Pummeler closes the gap at full speed; the matchup is now seat dependent, near even. Finding, not re-pinned. |
| `RosterNumbers1_ReefRunnerBeatsTheWindrunner` | `left0` 0.322 (was 0.218); still a seat-0 win, end tick 299 (was 330) | pinned margin of a roster bar; moves in Water's favour by design of C. |
| `RosterNumbers2_SpoutlingAgainstRocRider` | `left1` 0.094 (was 0.125); still a seat-1 (Roc Rider) win, end tick 415 (was 392) | same. |
| `RosterNumbers2_FightWithoutASpoutlingIsUntouched` | Windrunner against Grasper: end tick 226 (committed sweep 237) | compares with a committed earlier sweep; C changes the Grasper's dry-ground speed. |

If you accept the three roster numbers as pins, they are one-line re-pins (values above).

## 4. Seed and checks

Base seed **6428197350846**, one seed for every cell, each cell once.

- **Derived seeds.** `seedcheck/check_p013_seeds.py` (with `seedlib.py`, the same derivation as `SeedDerivation.GameSeed`, mirrored from the earlier scratch checker) computes the 384 derived seeds of the run (10 cells) and compares them with the derived seeds of every spent base seed in all 36 cells (4 raid scripts and 16 matchups on each of two maps) for game indices 0 to 255, and with every spent base number itself. Spent numbers: **27148** (every 4 to 20 digit number on a line containing "seed" in `rts/docs`, `rts/tools`, `rts/tests`, `rts/data` of the tree and of every `refs/remotes/origin` ref, plus 7105284639182, 8836402715593, 3951846027715, 6083519274027, 4417268905531, 5290317746113, 9317408256421, 7701042219, 20261128, 20261219, 20261223). Result (`seedcheck/output.txt`): **0 collisions in 384, 384 distinct**; positive control, the spent base 9317408256421, collides in 384 of 384. A second candidate 5827140963358 also gave 0 and was not used. The other builder's 4829371650284 was not used and is not in this run.
- **Seed text on origin.** `git grep -l 6428197350846` over every `refs/remotes/origin` ref printed nothing before the stub commit `6cf2246` (positive control: 9317408256421 matched 49 refs).
- **Data.** Control = `rts/data` of `8e830d1` (`git archive`); new arm = `rts/data` of this branch at `da532fa`. Content digests in the records: control `c659d87052519dd5`, new `10f15e2908c29393`. One harness binary for all arms (the build of this branch before the merge with `dd19b49`; the merge changed only harness-side code). The `aggressive_s5_rxdd` cells ran on a `git archive da532fa` data copy for the same reason (the merged `ai_eval.json` has a key the older binary does not know).
- **Commands.** `scripts/run_m.sh <arm> <profile> <data> <cell:games>...`, per cell: `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<scratch> dotnet Rts.Tools.BalanceHarness.dll --data <data> --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 6428197350846 --jobs 2 --out <arm>/<cell>`. Cells: `fire_vs_water`, `earth_vs_water`, `skai_vs_water` 72; `water_vs_water`, `fire_vs_skai`, `earth_vs_skai`, `earth_vs_fire`, `fire_vs_fire`, `earth_vs_earth`, `skai_vs_skai` 24 (new arm); control arm: the three 72-game cells and the six collateral cells; information arm: `aggressive_s5_rxdd`, `fire_vs_water`, `earth_vs_water`, `skai_vs_water`, 24 each. Tables: `python3 -I analyze_p013.py <folder>` (output `analysis_out.txt`). Records: `new/`, `ctl/`, `rxdd/` (`balance.jsonl`, `balance.md`, log).
- **Cells re-run because of the kill, the full disk and the restart (nothing partial is counted).** Another builder's `pkill -9 -f BalanceHarness` (about 23:30 UTC, 14 Dec) killed the control `skai_vs_water` (22 of 72 games recorded, no `balance.jsonl`) and `earth_vs_water` (none); the disk then filled and the information cell `rxdd skai_vs_water` failed (stack trace in `killed_logs/`), and the first re-run of the two control cells was cut by the container restart (`cache_ctl` deleted, cells restarted from scratch). All three were re-run in full with the same seed and the same data folders: control `skai_vs_water`, control `earth_vs_water`, `rxdd skai_vs_water` (the last once more after the schema error above, on the `da532fa` data copy). The new arm finished at 22:28 UTC, before the kill, and its 10 cells are complete. A final check of every cell of every arm: expected game count (72 or 24), distinct game indices, valid JSON on every line, no undecided game, no worker failure in the log: **all 21 cells pass**. Games are deterministic, so a re-run is not a new sample. The `full2` test run finished at 23:09, before the kill; the last full run (`full3`) started after the restart.

## 5. Bars of proposal section 4

| # | Bar | Number | Result |
| --- | --- | --- | --- |
| 1 | `fire_vs_water`: Water wins at least 12 of 72 | **31** of 72 (Wilson 32.3 to 54.6); control 7 | **PASS** |
| 2 | `earth_vs_water`: Earth wins 47 to 60 of 72; below 47 is a conflict to report | Earth wins **34** of 72 (Water 38); control Earth 47 | **CONFLICT (question 3): not a pass.** Earth is 13 under the floor; A + C moves Water's wins from 25 to 38 here (18 games to Water only, 5 to Earth only, sign p 0.0106) |
| 3 | `skai_vs_water`: reported; aim at least the control | Water **4** of 72 (control 3; 4 flips to Water, 3 to Skai, p 1.0) | reported; meets the aim, no measurable change |
| 4 | `water_vs_water`: slot 0 wins 6 to 18 of 24 | slot 0 **13**, slot 1 11, undecided 0 | **PASS** |
| 5 | Collateral (C: report only) | six cells of 24 games: result, end tick and play signature differ in **0** games of 144; state hash differs in all 144 (the digest) | reported; as expected for a pure digest change (slot 0 wins equal in every cell: 12, 12, 13, 11, 5, 14) |
| 6 | Mechanism: median Spoutlings per Water slot-game in `fire_vs_water` at least 1.2 times the control's | **33 against 27, ratio 1.222** (means 34.4 against 28.3); `burnout_doused` per Fire slot-game: mean 27.2, median 26 (control mean 18.8, median 17) | **PASS** by 0.022 |
| 7 | Information | below | reported |

Item 7 (new arm; control in brackets), Water slot-games:

| Cell | Army supply at 300 s / 450 s (median) | Leviathans per game (mean) | Water wins by opening |
| --- | --- | --- | --- |
| `fire_vs_water` | 27.5 / 34 (28 / 26.5) | 2.26 (0.97) | fast_expand 8 of 17, grasper_pressure 7 of 10, leviathan_tech 7 of 22, standard 9 of 23 (control 2, 1, 2, 2) |
| `earth_vs_water` | 32.5 / 48.5 (33.5 / 43) | 1.40 (0.03) | 7 of 20, 10 of 14, 7 of 15, 14 of 23 (6, 7, 3, 9) |
| `skai_vs_water` | 24 / 20.5 (21 / 16) | 2.68 (2.64) | 0 of 17, 2 of 17, 1 of 14, 1 of 24 (1, 0, 1, 1) |

Information only (no bar): `aggressive_s5_rxdd` in both slots, new data, 24 games each: Water wins **15** of 24 against Fire, **18** of 24 against Earth, **5** of 24 against Skai (Wilson 9.2 to 40.5).

## 6. What the numbers do and do not show

- A + C together lift Water against Fire from 7 to 31 of 72 and against Earth from 25 to 38 of 72 on a fresh seed; the proposal's fresh-seed warning (probes were chosen on the games they were measured on) is answered for Fire: the effect did not shrink, it grew (the earlier A-alone count was 21 of 72, C alone 11 of 24). The two options were never measured separately in this run, so the share of each is not known; C's probe was the larger on Fire.
- The conflict of question 3 is real and the numbers are in: with both built, Earth falls from 47 (exactly the floor) to 34 of 72 against Water, while Fire's Water half passes by a wide margin (31 against 12). Choosing which comes first is the developer's decision; this run changed no bar.
- The Water side does not move against Skai (4 against 3 of 72): nothing here touches that, as the proposal said.
- Bar 6 passes narrowly (ratio 1.222 against 1.2) and compares the built combination with the control, so it includes C's effect on production, not A's weights alone.
- The `rxdd` information cells (24 games each, one seed) are far too small to distinguish `rxdd` from `aggressive_s5`; they show only that the Standard difficulty keeps Water's gain.
- The run is one seed. The effect sizes (flips 29 to 5 on Fire, 18 to 5 on Earth) are far outside a coin flip, but a different seed would give different counts.

## 7. Not checked

- A and C separately on this seed (only the built combination and the control).
- Maps other than `prototype_1v1`, and any human play.
- The Water side of `aggressive_s5_rxdd` in 72-game cells; `rxdd` against the other factions.
- The Unity hash check: the PC session must repeat it. Documents that state hashes and that I did NOT edit: `rts/docs/HANDOFF_UNITY.md` (lines 23 to 26, 45 and 90: smoke `433a4c0c38556d50`, economy_smoke `86fb867f29d4bdb9`, earth_smoke `7346a883211d532f`, fire_smoke `bf332a6ec5ee029e`; new values smoke `76a74cdd2ab974bc`, economy_smoke `bec8d34ecb4b1776`, earth_smoke `a09b4c73af0fee04`, fire_smoke `bc8b8492b31711f9`), `rts/docs/STATUS.md` (history text), `rts/docs/proposals/P-013-water-strength.md` (digest `c659d87052519dd5`, now `10f15e2908c29393`); `CLAUDE.md` states no hash. Older replays are refused (digest moved).
- Whether the six red tests should be re-pinned or reworked (section 3).
- No `rts/src` review is needed (no source change), but `rts/src/Sim` and `rts/src/Ai` were not touched by this branch beyond what main brought in.
