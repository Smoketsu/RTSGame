<!-- rts/docs/reports/skirmish_cpu/timing_ab/README.md: report of the ranged-attack timing A/B (CPU plan work item 3, steps 2 to 5; SOLSTICE_UNITY.md section 2): the original two-tick hit delay against the 18-unit candidate table of commit 5155639, on the same Standard profile, seeds and commands. A measurement for the developer's decision, not a gate. -->
# Ranged-attack timing table: control (2 ticks) against candidate (4 to 10 ticks)

**Nothing was tuned, no game rule, AI, tuning value, bar or test expectation was changed, and nothing was re-pinned.** Branch `review/timing-ab` from `origin/main` 963ede6. The harness binary is that build (Release, .NET SDK 8.0.134, 4-core shared machine, `--jobs 2`), copied to a scratch folder; the commits of this branch add only this folder. Predeclared (committed before any comparison game): `PREDECLARED.md`; one erratum (`PREDECLARED_ERRATUM.md`: the 16 ordered cells are not all valid matchup IDs, see A) and one addendum (`PREDECLARED_ADDENDUM.md`: predictor bars on the held-out set) were committed before the runs they concern. No game or seed was dropped; no run crashed or was cut short (the only launch that failed was refused in 0.3 s before any game, see the erratum).

| | control | timing |
|---|---|---|
| data | `rts/data` of this branch (copy) | the same copy with only the 18 `rts/data/units/**` files of 5155639 (`git show 5155639:<path>`) |
| content digest printed by the harness | `c659d87052519dd5` | `876fe2d5652ac55b` |

`diff -r` of the two folders: exactly 18 files differ, 18 changed lines in total, every one the `hit_delay_ticks` line (checked). The terrain commit b4bbce1 and `ElementalTiming.csv` are not part of either arm. Both seats play `aggressive_s5_rxdd` in every AI game. **Base seed 3162580947381**, derived with `SeedDerivation.GameSeed` (seeds of all 192 matches and 32 raids in `seeds.csv`; identical in both arms, verified); freshness proof in `PREDECLARED.md` (0 collisions with the spent list, `20261128/20261219/20261223` and the P-013 re-measure's 6428197350846; checker `seedchk_Program.cs.txt`).

## The 18 delays

20 ticks per second, so 1 tick = 50 ms. Old value 2 ticks = 100 ms for all 18. Ranged shots, kills and dead-target shares are over the 192 match games of each arm; fight columns over the 1524 value-matched decided fights of B.

| unit | ticks old -> new | ms old -> new | fights: decided, wins old -> new | fights: own-side margin old -> new | ranged shots old -> new | dead-target share old -> new | kills credited old -> new |
|---|---|---|---|---|---|---|---|
| earth.guardian | 2 -> 4 | 100 -> 200 | 132, 36 -> 37 | -0.414 -> -0.410 (+0.004) | 1432 -> 1731 | 2.0% -> 4.2% | 40 -> 46 |
| earth.lancer | 2 -> 5 | 100 -> 250 | 132, 100 -> 84 | +0.182 -> +0.093 (-0.089) | 67629 -> 69314 | 3.1% -> 6.8% | 6868 -> 6826 |
| earth.sentinel | 2 -> 4 | 100 -> 200 | 132, 60 -> 61 | -0.145 -> -0.134 (+0.011) | 14304 -> 15044 | 1.3% -> 2.8% | 507 -> 566 |
| earth.siege_beast | 2 -> 6 | 100 -> 300 | 132, 89 -> 86 | +0.071 -> +0.048 (-0.024) | 137 -> 173 | 2.9% -> 2.3% | 57 -> 49 |
| fire.ember_slinger | 2 -> 5 | 100 -> 250 | 132, 77 -> 79 | -0.031 -> -0.035 (-0.003) | 28102 -> 31029 | 2.4% -> 5.4% | 1574 -> 1708 |
| fire.magma_mortar | 2 -> 6 | 100 -> 300 | 132, 49 -> 39 | -0.172 -> -0.231 (-0.059) | 478 -> 629 | 0.8% -> 7.5% | 102 -> 154 |
| fire.pyroclast | 2 -> 5 | 100 -> 250 | 132, 56 -> 57 | -0.161 -> -0.159 (+0.002) | 6 -> 50 | 0.0% -> 6.0% | 3 -> 5 |
| fire.skyburner | 2 -> 5 | 100 -> 250 | 132, 42 -> 41 | -0.174 -> -0.207 (-0.033) | 74500 -> 93024 | 3.0% -> 6.9% | 5610 -> 6601 |
| skai.roc_rider | 2 -> 5 | 100 -> 250 | 126, 82 -> 82 | +0.409 -> +0.396 (-0.012) | 44400 -> 48109 | 2.7% -> 7.4% | 3832 -> 4009 |
| skai.stormcaller | 2 -> 4 | 100 -> 200 | 132, 5 -> 6 | -0.432 -> -0.419 (+0.014) | 259 -> 633 | 0.4% -> 3.3% | 27 -> 95 |
| skai.talon_archer | 2 -> 5 | 100 -> 250 | 132, 34 -> 36 | -0.262 -> -0.264 (-0.002) | 40656 -> 46297 | 1.7% -> 5.1% | 1913 -> 1995 |
| skai.thunderhead | 2 -> 5 | 100 -> 250 | 132, 116 -> 114 | +0.649 -> +0.634 (-0.014) | 1944 -> 2947 | 3.2% -> 8.9% | 651 -> 874 |
| skai.windrunner | 2 -> 4 | 100 -> 200 | 132, 36 -> 38 | -0.296 -> -0.265 (+0.031) | 101493 -> 112955 | 2.3% -> 5.6% | 3600 -> 3817 |
| water.ink_lobber | 2 -> 10 | 100 -> 500 | 132, 54 -> 46 | -0.151 -> -0.185 (-0.034) | 757 -> 663 | 1.5% -> 6.0% | 156 -> 139 |
| water.leviathan | 2 -> 6 | 100 -> 300 | 132, 126 -> 126 | +0.769 -> +0.757 (-0.013) | 2028 -> 1880 | 0.3% -> 2.6% | 1968 -> 2028 |
| water.reef_runner | 2 -> 4 | 100 -> 200 | 132, 42 -> 43 | -0.284 -> -0.275 (+0.009) | 60484 -> 61617 | 1.3% -> 3.3% | 2007 -> 2054 |
| water.shellback | 2 -> 4 | 100 -> 200 | 122, 95 -> 95 | +0.522 -> +0.517 (-0.005) | 6988 -> 6751 | 0.7% -> 1.7% | 241 -> 226 |
| water.spoutling | 2 -> 5 | 100 -> 250 | 132, 14 -> 14 | -0.405 -> -0.395 (+0.010) | 51227 -> 50463 | 1.8% -> 5.0% | 2881 -> 2764 |

Own-side margin = value left of the unit's side minus value left of the opponent side, as a fraction of start value, averaged over its decided fights (both seats). Unchanged for comparison: `earth.bruiser` +0.034, `fire.slagfist` +0.058, `water.grasper` +0.067 (all melee, no delay change). "Ranged shots" counts every non-melee shot fired by units of that definition in the 192 match games of the arm (structures such as towers are in `units.csv`).

## Step 1: what breaks (no re-pinning)

Throwaway local branch (never pushed, deleted afterwards) = this branch plus `git cherry-pick 5155639`. Built and tested with `dotnet test rts/RtsGame.sln -c Release`, nothing edited.

- First the named fixtures (`P003CombatTests`, `MissingRosterTests`, `HeldOutTests`, `HarnessUnitTests`, `HarnessBatchTests`, `FightSimTests`, every predictor test, and every test whose name contains Determinism, Golden, Replay or StateHash): Sim.Tests 162 selected, 9 failed (14 min 48 s); Replay.Tests 33 of 33 passed; Net.Tests matched none.
- **Then the whole suite**: Replay.Tests 33 passed, Net.Tests 33 passed, **Sim.Tests 1639 tests: 30 failed, 1608 passed, 1 skipped** (1 h 11 min under load). Total 1705 tests, 30 failures.
- The first 9 failures (the fixtures above) were re-run on this branch without the cherry-pick: all 9 pass there. The other 21 were not re-run on the control (main's CI is the control; not verified here).

| class | count | tests |
|---|---:|---|
| (a) pinned state hash, end tick or committed game result | 19 | A5_4_EarthRegressionPins (2 cases), Ai1_SkaiVersusWaterIsUnchanged, Ai1_PinsAreUnchanged, OldProfiles_FixedSeedGamesKeepTheirHash, H5_AblationPlaysThePreAiHGame, P6_AblationPlaysThePreAiPGame, Bs7_ / Dd7_ / Sp14_CandidateGameTwiceAndSwitchOffIdentical, S3SelfGame_IsUnchangedByPackagesRAndL, AblationBlind_TracedGame_IsUnchangedByPackageC2, AiVsAi_FinalHash_MatchesTheV2Reference, E18_EarthSmokeRunsTwiceToOnePinnedHash, F16_FireSmokeRunsTwiceToOnePinnedHash, Wc22_EconomySmoke, SingleRunMode_IsUnchanged, ObservationOn_KeepsThePinnedFullGameHash, RefusalObservation_ChangesNoCommand |
| (b) pinned timing literal | 7 | R2_1_DefinitionsMatchTheSpec (asserts 2 ticks), Loader_HitDelayTicks and Batch_FloorExitCodes and HqFloor_ArithmeticFailsAndPasses (their data edit looks for the text `"hit_delay_ticks": 2`, which is no longer in shellback.json or windrunner.json, so the edit helper throws), HitDelayCorrection_CleanRowNotEmpty (lobber delay 2), MechanicPresence_EachRow (assumes the lobber's delay is under `hit_delay_ignore_ticks`), B5_DelayedShotKeepsTheFactorOfItsFireTick (hit expected at fire tick + 2) |
| (c) pinned fight outcomes (balance numbers) | 4 | DefaultUnchanged_PlanAndOnlyMatchCommittedSweep (committed sweep line: end tick 316 now 286), RosterNumbers1_FightWithoutAReefRunnerIsUntouched, RosterNumbers2_FightWithoutASpoutlingIsUntouched, RosterNumbers2_SpoutlingAgainstRocRider (value left 0.125 no longer produced) |
| (d) schema or validation rejection | 0 | none: every schema rejection test still passes |
| (e) other | 0 | none |

Each failing test, with the first failing assertion, is in `step1_failures.csv`. Where only the first failing assertion of a test was seen the count is of tests, not of pins. The schema accepts delays up to `WeaponDefinition.MaxHitDelayTicks`; the lobber's 10 passes the loader.

## A. Matches (192 games per arm, `--balance`, `prototype_1v1`)

Command (the form of `p012_remeasure` and `water_strength`; `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<cache>`): `--balance --profile aggressive_s5_rxdd --maps prototype_1v1 --matchups <cells> --games <24 or 12> --seed 3162580947381 --max-game-seconds 2400 --fights-from <fights.jsonl of that arm> --jobs 2`. The harness accepts only cells with factions in ordinal order (erratum), so the six mixed cells were played for 24 games (the harness seats the first-named faction in slot 0 on even games, so each ordered pairing has 12 games) and the four mirror cells for 12. The harness's own four trust checks were not used as gates; in the mixed run `balance_use`, `balance_predictor` and `balance_unspent` fail and `balance_openings` passes in both arms. 24 games per pairing detect only large shifts: a 12-to-12 split has a 95% Wilson interval of about 31% to 69% for either side.

Per unordered pairing (wins are of the first-named faction first; no draws, no undecided game in any cell of either arm):

| pairing | games | control wins | timing wins | control median s | timing median s |
|---|---:|---|---|---:|---:|
| earth vs earth | 12 | (mirror) slot 0 won 5 | (mirror) slot 0 won 4 | 618.0 | 674.2 |
| earth vs fire | 24 | earth 13, fire 11 | earth 8, fire 16 | 577.6 | 574.3 |
| earth vs skai | 24 | earth 0, skai 24 | earth 2, skai 22 | 585.2 | 663.7 |
| earth vs water | 24 | earth 17, water 7 | earth 16, water 8 | 586.1 | 613.9 |
| fire vs fire | 12 | (mirror) slot 0 won 6 | (mirror) slot 0 won 5 | 496.6 | 551.4 |
| fire vs skai | 24 | fire 2, skai 22 | fire 2, skai 22 | 573.5 | 617.5 |
| fire vs water | 24 | fire 12, water 12 | fire 17, water 7 | 648.5 | 681.5 |
| skai vs skai | 12 | (mirror) slot 0 won 3 | (mirror) slot 0 won 6 | 600.3 | 648.2 |
| skai vs water | 24 | skai 23, water 1 | skai 23, water 1 | 596.3 | 691.6 |
| water vs water | 12 | (mirror) slot 0 won 5 | (mirror) slot 0 won 6 | 708.0 | 593.9 |

Per faction over its cross-faction games (72 each; mirror games excluded because every one gives the same faction a win and a loss); Wilson 95% interval of the win share:

| faction | control wins | control share [Wilson] | timing wins | timing share [Wilson] | median length control -> timing |
|---|---:|---|---:|---|---|
| earth | 30 / 72 | 41.7% [31.0, 53.2] | 26 / 72 | 36.1% [26.0, 47.6] | 582.9 -> 608.2 s |
| fire | 25 / 72 | 34.7% [24.8, 46.2] | 35 / 72 | 48.6% [37.4, 59.9] | 582.4 -> 635.1 s |
| skai | 69 / 72 | 95.8% [88.5, 98.6] | 67 / 72 | 93.1% [84.8, 97.0] | 584.1 -> 658.1 s |
| water | 20 / 72 | 27.8% [18.8, 39.0] | 16 / 72 | 22.2% [14.2, 33.1] | 596.3 -> 658.5 s |

Overall median game length 584.1 s -> 628.8 s (paired by seed: +24.7 s, bootstrap 95% [-1.5, +48.9]). The same derived seed gave the same final hash in 0 of 192 games (the games part at the first shot), the same winner faction in 163 of 192, a different one in 29.

- **Winner changes, control to timing (29 games):** earth to fire 7, fire to earth 2, skai to earth 2, water to earth 2, earth to water 3, skai to fire 1, fire to skai 1, water to fire 7, fire to water 2, water to skai 1, skai to water 1. Net by faction: **fire +10**, earth -4, skai -2, water -4. Exact sign tests on gained against lost games: fire 15 against 5 (p = 0.041, one of four uncorrected tests), the others p = 0.45 to 0.69.
- Every faction's two intervals overlap. With 72 games per faction, only a shift of roughly 15 to 20 points or more would separate the arms; the fire movement (+14 points, from 11 to 16 of 24 wins against earth and 12 to 17 of 24 against water) is the largest and is suggestive, not established.

## B. Fixed-composition fight sweep

`--fights --fight-settings rts/data/scripts/fights/fire_faction.json --jobs 2` (the only shipped settings that cover all four factions: 16 combat units and 4 compositions, flat 750, 1200 and 1500; its own base seed 20261118 kept). 1800 fights per arm, 266 mismatched-value fights left out of the tables (`FIGHTS` lines: control decided 1786, stalemates 13, unresolved 1; timing decided 1785, stalemates 14, unresolved 1; the design-rule checks pass and fail identically, 3 of 8, the roc_rider/leviathan exchange ratio 11.2 -> 8.8). `fights_compare.csv` holds every fight, `fights_compare.txt` the tables.

| | value |
|---|---|
| value-matched fights, decided in both arms | 1524 (decided in one arm only: 0) |
| **fights whose winner flips** | **81 of 1524 (5.3%)**: all on flat; 76 involve one of the 18 units in a seat (the other 5 are mix against mix or involve only unchanged units) |
| median change in the seat-0 margin (value left of seat 0 minus seat 1), timing minus control | 0.000 (mean +0.001): flips run both ways |
| median absolute change | 0.023; 75% of fights change at all |
| median change in the unchanged winner's value left | 0.000 over 1443 fights |
| median change in duration | +0.2 s (mean +0.5 s) |
| seat wins control -> timing | seat 0: 754 -> 777; seat 1: 770 -> 747 |

Per-unit movement is in the 18-unit table above. Largest falls in own-side margin: earth.lancer -0.089 (100 -> 84 wins), fire.magma_mortar -0.059 (49 -> 39), water.ink_lobber -0.034 (54 -> 46), fire.skyburner -0.033. Largest rises: the unchanged melee units, water.grasper +0.067, fire.slagfist +0.058, earth.bruiser +0.034, and skai.windrunner +0.031. The fights are deterministic functions of data and seat (no random draw beyond the sweep's fixed seeds), so the 81 flips are exact for these compositions, but they are not independent samples of the game.

## C. Predictor (`--predict-fights`)

What the evaluator does for delays over two ticks: `PredictEvaluator.MechanicsPresent` counts the mechanic `hit_delay` as present in a fight only when some weapon's `HitDelayTicks` is above `hit_delay_ignore_ticks` (`rts/data/scripts/fights/predict.json`, 2), and `clean` means no unmodelled mechanic present. With control data no weapon is above 2, so `hit_delay` is never present and the clean row is the fights with none of drench, splash, momentum, regeneration. With the timing table `hit_delay` is present in every fight that fields one of the 18 units, so the clean row nearly disappears and the clean-accuracy test of the decision rule loses its sample. The predictor formula itself (`FightPredictor`) is unchanged and does not model the delay.

Sweep (`fire_faction.json`; predictor profile `aggressive_s5`; tables in `predict_compare.txt`, `predict_mechanics.csv`):

| | control | timing |
|---|---|---|
| decided fights / correct / accuracy | 1524 / 1052 / 0.690 | 1524 / 1061 / 0.696 |
| clean row (no unmodelled mechanic) | 184 decided, 171 correct (0.929) | **6 decided, 4 correct** |
| `hit_delay` present: decided fights, accuracy | 0, - | **1506**, 0.701 (absent 0.333 over 18) |
| `hit_delay` the only mechanic present | 0 | 178 (accuracy 0.933) |
| splash only / momentum only / regeneration only (decided) | 424 / 162 / 106 | 12 / 0 / 0 |
| decision of the proposed rule | SIMULATE | SIMULATE |

Held-out set (`heldout2.json`, Skai and Water units only, candidate `aggressive_s5_fp2`, baseline `aggressive_s5`, the P-006 v2b form):

| | control | timing |
|---|---|---|
| decided / correct / accuracy | 1596 / 1339 / 0.839 | 1597 / 1340 / 0.839 |
| clean row | 72 decided, 59 correct (0.819) | 0 decided |
| `hit_delay` present: decided fights, accuracy | 0, - | 1597 (every decided fight), 0.839; only-hit_delay 72 fights, 0.792 |
| bars B1 to B7 | 6 of 7 pass; B5 fails (3 pairs below 0.40, worst stormcaller vs reef_runner 0.200) | 6 of 7 pass; B5 fails (2 pairs below, worst stormcaller vs grasper 0.200) |
| decision | SIMULATE (clean accuracy 0.819 below 0.85) | **FIX_FORMULA** |

The change of decision on the held-out set is produced by the empty clean row, not by a change of accuracy: the rule's clean-accuracy condition cannot fire with no clean fights. The bars B1 (0.810 -> 0.815), B3 (0.816 -> 0.804) and B6 (0.867 -> 0.853) move by under 0.015.

## D. Raids (`--response --profile aggressive_s5_rxdd --seeds 8 --seed 3162580947381 --only response_worker_raid_<faction>.json --raid-observe`)

Diagnostic scenarios (not part of the counted ten-scenario suite; used here only as a comparison between arms). The raiders are Skai Windrunners (delay 2 -> 4 ticks) against the AI under test, which plays the faction named; the defenders' own weapons also change. Both checks = the legacy proximity part and the worst-wave worker loss (at most 3). `workers killed` = sum over the 8 games and 2 waves of the legacy-window kills. 8 games per cell; each cell has 8 distinct final hashes in each arm and none equals its counterpart across arms.

| AI faction | both checks passed control -> timing | completed coverage passed | workers killed | worst-wave loss (max) |
|---|---|---|---|---|
| skai | 8 -> 6 | 6 -> 8 | 23 -> 20 | 3 -> 4 |
| water | 8 -> 7 | 8 -> 8 | 12 -> 19 | 2 -> 6 |
| earth | 7 -> 7 | 8 -> 8 | 10 -> 23 | 2 -> 6 |
| fire | 7 -> 4 | 8 -> 8 | 13 -> 27 | 3 -> 6 |

Workers killed rise for Water, Earth and Fire (12 -> 19, 10 -> 23, 13 -> 27) and the worst wave goes from 2 or 3 to 6; Skai is flat. With 8 games a cell, counts of this size are consistent with noise for the pass counts but the three kill totals move together in one direction (`raids.csv`, `raids.txt`).

## E. Combat observations (all 384 match games replayed read-only)

Observer: `timingobs_Program.cs.txt` (scratch tool built outside the solution, not in `rts/tools`, so `rts/src/Sim`, the harness and its tests are untouched; the batch mode does not record these metrics). It replays each A game as `GameRunner.Play` does and reads the events; in **all 384 games its result, end tick and final state hash equal the `--balance` record** (0 mismatches). Definitions are in `PREDECLARED.md`. Dead-target shot = a non-melee shot with no landed hit whose target had died at or before the landing tick; the "wasted damage" figure is the sum of the attacker's base weapon damage over those shots (before armour and modifiers). Shots absorbed by a shield dome at fire time (14,905 control, 15,406 timing) are a separate, unchanged class; 250 and 696 shots were still in flight at game end.

| per arm, 192 games | control | timing |
|---|---:|---:|
| first kill of a mobile unit, median | 159.4 s | 162.0 s |
| first kill of an armed non-worker, median | 188.2 s | 188.3 s |
| games with a tick on which both sides lose a mobile unit | 155 | 150 |
| such ticks / units dying on them | 333 / 684 | 315 / 665 |
| ranged shots | 549,040 | 606,475 |
| landed | 522,506 | 559,411 |
| **dead-target shots** (share of ranged shots) | **11,379 (2.07%)** | **30,962 (5.11%)** |
| nominal damage wasted on dead targets | 134,276 | 362,038 |
| worker losses (both slots) | 5,301 | 5,817 |
| army value lost, all windows, both sides (common + rare cost) | 3,314,175 (sum of the four bucket rows below) | 3,544,935 |

Army value lost per game-time bucket (sum over 192 games): 0 to 300 s 281,050 -> 283,275; 300 to 600 s 2,511,415 -> 2,638,085; 600 to 900 s 504,895 -> 599,825; 900 s on 16,815 -> 23,750. Ten-second windows with a death: 6,692 -> 7,091; median one-sidedness (`|lost_0 - lost_1| / (lost_0 + lost_1)`, 1 = one side only) 0.724 -> 0.695; share of fully one-sided windows 46.6% -> 46.0%.

Paired by derived seed (192 pairs; the games diverge at the first shot, so this pairs only the shared opening; mean difference, bootstrap 95% interval, 2000 resamples):

| metric (timing minus control) | mean | 95% interval |
|---|---:|---|
| dead-target share of ranged shots | +3.04 points | [+2.83, +3.27] (higher in 188 of 192) |
| dead-target shots per game | +102 | [+93, +111] |
| first kill of a mobile unit | +0.36 s | [+0.05, +0.91] (later in 146, earlier in 5) |
| simultaneous-death ticks per game | -0.09 | [-0.35, +0.16] |
| worker losses per game | +2.7 | [+0.1, +5.4] |
| army value lost per game | +1,202 | [+82, +2,312] |
| game length | +24.7 s | [-1.5, +48.9] |

Per faction (seat-games: each faction's seats in cross games and both seats of its mirror games, 96 per faction): worker losses of that faction control -> timing earth 1609 -> 1642, fire 1438 -> 1536, skai 617 -> 851, water 1637 -> 1788; share of its units' ranged shots that hit a dead target 2.3% -> 5.3% (earth), 2.5% -> 5.8% (fire), 2.1% -> 5.5% (skai), 1.3% -> 3.5% (water) (`combat_by_faction.csv`, `units.csv`, `games_*.csv`).

## What the data says

- **The mechanical effect is large and certain.** Every ranged unit with a longer delay puts about 2.7 times as many shots on dead targets (11,379 to 30,962; 2.1% to 5.1% of all ranged shots; per unit up to 8.9% for the Thunderhead and 7.5% for the Magma Mortar), games are about 8% longer, the median first kill is 2.6 s later pooled (+0.36 s paired by seed, median +0.1 s = 2 ticks, since both arms share the opening) and more workers and army value are lost per game. Simultaneous deaths do not change (1.7 and 1.6 such ticks per game).
- **Who loses in direct fights:** the long-delay, high-volume ranged units lose margin: Earth Lancer (-0.089), Fire Magma Mortar (-0.059), Water Ink Lobber (-0.034, the 10-tick unit), Fire Skyburner (-0.033). **Who gains:** units with no delay change (melee: Water Grasper, Fire Slagfist, Earth Bruiser) and the short-delay units against long-delay ones (Windrunner +0.031). The Thunderhead (+0.634), Roc Rider (+0.396), Leviathan (+0.757) and Shellback (+0.517) stay far ahead and the Stormcaller, Spoutling and Guardian stay far behind, so no unit changes tier.
- **Faction level in the matches (low certainty):** Fire gains (34.7% -> 48.6% of cross games, 15 flips won against 5 lost), Water falls (27.8% -> 22.2%), Earth falls (41.7% -> 36.1%), Skai stays at about 94%. The Skai edge over Fire, Earth and Water is untouched. All intervals overlap; the fire result is the only one that a sign test puts near 5%, and that is one of four tests.
- **Early-raid defence is worse for Water, Earth and Fire** (workers killed 12 -> 19, 10 -> 23, 13 -> 27 over 8 games, worst wave up to 6), consistent with the Windrunner's longer delay not helping and the defenders' own units landing later.
- **Predictor:** its accuracy does not move (0.690 -> 0.696; 0.839 -> 0.839). Its diagnostic structure does: the clean row (the only row that measures the formula without an unmodelled mechanic) goes from 184 decided fights to 6, and the held-out decision flips from SIMULATE to FIX_FORMULA for that reason only.

## What was not measured

Unity visuals, projectile timing, replay parity and the `ElementalTiming.csv` check (not .NET); any profile other than `aggressive_s5_rxdd` and any map other than `prototype_1v1`; matches against a human or a weaker difficulty; the terrain commit b4bbce1 and the combined branch; the Tidecaller Wave and other ability timing; the Brinecaster/Grand Shell (a structure weapon, not in the 18); the HQ floor under the new table (the harness's `rule6_hq_floor` check fails identically in both arms); unit-level attribution of match results (the match data show shots and kills per unit, not why a game was won); the full test suite on the control (only the 9 failing fixtures that were first run were re-run there); the fights' value-mismatched 266 entries (left out as the harness does); other seeds (one base seed, 192 games per arm: a second set would be needed to separate the faction shifts from noise); a second fight seed. The observer's dead-target count is exact for the primary hit only; blast damage that lands on dead units is not counted. Draws and undecided games never occurred, so those columns are zero by observation, not by exclusion.

## What would have to be re-pinned if the timing table is adopted

The 30 tests of Step 1 (`step1_failures.csv`), after explaining each difference: 19 game-hash pins (smoke scripts, the Ai1 and OldProfiles trace pins, ablation games, S5 candidate-game pins, Earth regression pins, the pinned raid hash, the single-run hash and the AiVsAi reference), 4 pinned fight records (the committed default sweep file and two roster-number fixtures), and 7 tests that hold the old literal (`R2_1_DefinitionsMatchTheSpec`, `Loader_HitDelayTicks`, `Batch_FloorExitCodes`, `HqFloor_ArithmeticFailsAndPasses`, `HitDelayCorrection_CleanRowNotEmpty`, `MechanicPresence_EachRow`, `B5_DelayedShotKeepsTheFactorOfItsFireTick`); the last group should be rewritten against an explicit fixture (a local data edit) rather than a new literal. Outside the tests: any committed smoke baselines or fight sweeps in docs, the harness balance reports that quote old hashes, and on the Unity side `ElementalTiming.csv`, the projectile table, the runtime effects and the editor check, which must agree with the chosen table (CPU plan work item 3, step 3). The predictor's `hit_delay_ignore_ticks` in `predict.json` (2) would need a decision: with the table adopted the clean row is empty unless the formula models the delay or the setting is raised.

## Files

`PREDECLARED*.md`; `step1_failures.csv`; `fights_compare.csv`, `fights_compare.txt` (B); `predict_compare.txt`, `predict_mechanics.csv` (C); `pairings.csv`, `factions.csv`, `games_compare.txt`, `games_control.csv`, `games_timing.csv` (A, E per game); `raids.csv`, `raids.txt` (D); `combat_overall.csv`, `combat_by_faction.csv`, `units.csv` (E); `seeds.csv`; analysis scripts `analyze_*.py`; scratch tools `timingobs_Program.cs.txt`, `timingobs.csproj.txt`, `seedchk_Program.cs.txt`. Bulky raw output (fight and balance records, observer lines, logs) stays under the scratch folder and can be regenerated deterministically with the commands above.

## Commands

All from the repository root, `H` = the copied harness `Rts.Tools.BalanceHarness.dll`, `D` = `data_control` or `data_timing`.

```
dotnet $H --data $D --fights --fight-settings rts/data/scripts/fights/fire_faction.json --jobs 2 --out <arm>/fights
dotnet $H --data $D --predict-fights --fight-settings rts/data/scripts/fights/fire_faction.json --from <arm>/fights/fights.jsonl --out <arm>/predict
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<cache> dotnet $H --data $D --balance --profile aggressive_s5_rxdd --maps prototype_1v1 --matchups earth_vs_fire,earth_vs_skai,earth_vs_water,fire_vs_skai,fire_vs_water,skai_vs_water --games 24 --seed 3162580947381 --max-game-seconds 2400 --fights-from <arm>/fights/fights.jsonl --jobs 2 --out <arm>/balance_mixed
(the same with --matchups earth_vs_earth,fire_vs_fire,skai_vs_skai,water_vs_water --games 12 --out <arm>/balance_mirror)
dotnet <observer dll> $D 3162580947381 <cell> 0 <24 or 12> aggressive_s5_rxdd    # per cell
dotnet $H --data $D --fights --fight-settings rts/data/scripts/fights/heldout2.json --jobs 2 --out <arm>/heldout
dotnet $H --data $D --predict-fights --profile aggressive_s5_fp2 --baseline-profile aggressive_s5 --from <arm>/heldout/fights.jsonl --fight-settings rts/data/scripts/fights/heldout2.json --out <arm>/heldout_predict
dotnet $H --data $D --response --profile aggressive_s5_rxdd --seeds 8 --seed 3162580947381 --only response_worker_raid_<skai|water|earth|fire>.json --raid-observe --jobs 2 --out <arm>/raid_<faction>.jsonl
python3 -I analyze_fights.py ...; analyze_games.py <scratch> .; analyze_predict.py <scratch> predict_mechanics.csv; analyze_raids.py <scratch> raids.csv
```

Step 1: `git cherry-pick 5155639` on a throwaway worktree branch, `dotnet build rts/RtsGame.sln -c Release`, `dotnet test rts/RtsGame.sln -c Release --no-build`.
