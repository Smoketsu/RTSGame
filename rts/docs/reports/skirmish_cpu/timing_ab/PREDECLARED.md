<!-- rts/docs/reports/skirmish_cpu/timing_ab/PREDECLARED.md: arms, seeds, commands and metric definitions of the ranged-attack timing comparison (CPU plan work item 3, steps 2 to 5), committed before any comparison game was run; never edited afterwards. -->
# Ranged-attack timing table A/B: predeclared design

Written and committed before the first comparison game. This is a measurement for the developer's decision, not a gate: there is no pass bar, nothing is tuned, no game rule, AI, tuning value or test expectation changes, no game or seed is dropped. A run that crashes or is cut short is re-run with the same seed and data (deterministic) and the report says so.

## Arms

One harness binary, built from this branch (`origin/main` 963ede6, Release), copied to a folder outside the checkout. Two data folders outside the checkout:

| Arm | Data folder | Content |
|---|---|---|
| control | `data_control` | exact copy of `rts/data` of this branch (every unit with `hit_delay_ticks` 2) |
| timing | `data_timing` | the same copy with only the 18 `rts/data/units/**` files of commit 5155639 replaced (`git show 5155639:<path>`); differs from control in exactly those 18 files and exactly in the `hit_delay_ticks` line (checked with `diff -r`). The terrain commit b4bbce1 is not included. |

Only `--data` differs between the arms. Both seats use the Standard profile `aggressive_s5_rxdd` in every AI game. The content digest printed by the harness for each folder is recorded in the report.

## Seeds

Base seed `B` = **3162580947381** (13 digits, picked before anything was run). Not spent, not the P-013 re-measure's declared 6428197350846, no match in `git grep` over every `refs/remotes/origin` ref. Checked with `SeedDerivation.GameSeed` (checker `seedchk_Program.cs.txt`): the 1,440 derived seeds of `B` (3 maps x 16 matchups plus the four raid scripts, games 0 to 23) are pairwise distinct and collide with none of the derived seeds (games 0 to 255) of the 25 spent base seeds of the task, 20261128, 20261219, 20261223 and 6428197350846; `B` is none of them; the positive control (base 20261207 against 20261205) overlaps, as it must. Every integer of 4 or more digits on any line mentioning "seed" in `rts/docs`, `rts/tools`, `rts/tests`, `rts/data/scripts` (42,996 numbers): none equals `B` or differs from it in the low 9 bits.

## Comparisons (same seeds, same commands in both arms)

Every command runs from the repository root with `--jobs 2` (shared 4-core machine), `H` = the copied harness DLL, `S` = the scratch folder, `D` = `data_control` or `data_timing`.

**B. Fight sweep** (first, because A and C reuse its records): `dotnet $H --data $D --fights --fight-settings rts/data/scripts/fights/fire_faction.json --jobs 2 --out $S/<arm>/fights`. This is the only shipped settings file that covers all four factions (16 combat units and 4 compositions, flat 750, 1200, 1500); its own base seed (20261118) is kept so the sweep stays comparable with earlier fight reports. Per fight: winner, value left, duration; fights whose winner flips between the arms (both seats counted as separate fights); median change in value left (timing minus control, over fights decided in both arms, in the seat-0 side's value; also over fights decided in both).

**C. Predictor**: `dotnet $H --data $D --predict-fights --fight-settings rts/data/scripts/fights/fire_faction.json --from $S/<arm>/fights/fights.jsonl --out $S/<arm>/predict`. Eligible fight counts by mechanic and the bars B1 to B6 as printed. The evaluator is read, not changed: `PredictEvaluator.MechanicsPresent` counts the mechanic `hit_delay` as present only for a weapon whose `HitDelayTicks` is above `hit_delay_ignore_ticks` (predict.json, 2); with control data no weapon is above 2, so `hit_delay` is never present; with timing data it is present in every fight that fields one of the 18 units.

**A. Matches**: `dotnet $H --data $D --balance --profile aggressive_s5_rxdd --maps prototype_1v1 --matchups <the 16 cells skai_vs_skai,skai_vs_water,...,fire_vs_fire> --games 12 --seed 3162580947381 --max-game-seconds 2400 --fights-from $S/<arm>/fights/fights.jsonl --jobs 2 --out $S/<arm>/balance` with `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache_<arm>` (the form of `rts/docs/reports/p012_remeasure/` and `water_strength/`, which ran their faction cells with `--balance`). 16 cells x 12 games = 192 games per arm. The harness seats the cell's two factions alternately (game g puts the cell's first-named faction in slot 0 when g is even), so a cell `a_vs_b` holds 6 games with `a` in slot 0 and 6 with `b`; the 12 games are the unit of the task's "ordered pairing". An unordered mixed pairing is the cells `a_vs_b` and `b_vs_a` (24 games, 12 with each faction in slot 0); a mirror pairing is its one cell (12 games). Reported per unordered pairing: wins by faction, draws and undecided, median game length (ticks, seconds); per faction over all its games; Wilson 95% intervals (z = 1.96) on the win fraction of decided games. 24 games per pairing detect only large shifts, and the report says so.

**D. Raids**: `dotnet $H --data $D --response --profile aggressive_s5_rxdd --seeds 8 --seed 3162580947381 --only response_worker_raid_<skai|water|earth|fire>.json --raid-observe --jobs 2 --out $S/<arm>/raid_<faction>.jsonl`. Reported per faction and arm: passes of the legacy checks, `completed_coverage` passes, workers killed (sum over the 8 games of the observation's per-wave killed counts).

**E. Combat observations**: a scratch observer (`timingobs_Program.cs.txt`, built outside the checkout; read-only, not part of the solution, the committed copy is documentation) replays each of the 384 A games exactly as `GameRunner.Play` does (same seed derivation `SeedDerivation.GameSeed(B, "prototype_1v1", <cell>, g)`, faction seating, setup, think and step order, 2400 s cap) and reads the events of each step. It is verified against the A records: result, end tick and final state hash must be equal in every game (a mismatch is reported and the game is re-run). No change under `rts/src/Sim` or `rts/tools`. Metrics, all per game, then summed or medianed per arm and per faction:

- **first kill**: tick of the first `UnitKilledEvent` whose victim is a mobile unit (no footprint, not an HQ); also the first such victim that is an armed non-worker unit ("first army kill"). Unit: ticks (20 per second). A game with none has no value and is counted separately.
- **simultaneous deaths**: ticks on which mobile units of both players die (at least one victim owned by each slot in the same step's `UnitKilledEvent`s). Reported as the number of such ticks per game and the number of units dying on them.
- **dead-target shots**: every non-melee `ShotFiredEvent` is remembered with its attacker, target and `LandTick`. At the step whose tick is the `LandTick`, the shot is *landed* if a `UnitDamagedEvent` with the same attacker and target is in that step's events (one event matches one shot); otherwise it is a *dead-target shot* if the target has a `UnitKilledEvent` at or before that tick, else *other not landed* (target removed another way, shell absorbed by a dome, etc.). Shots still pending when the game ends are counted apart. Wasted damage = the sum of the base `Weapon.Damage` of the attacker's definition over dead-target shots (before armour, uphill and modifiers; a lower bound is not claimed). Splash damage is not a shot and is not counted.
- **worker losses**: `UnitKilledEvent`s whose victim definition `CanGather`, by victim slot.
- **army value traded in ten-second windows**: each mobile armed non-worker victim adds its definition's `CostCommon + CostRare` (plain sum, no rare weighting) to the value lost by its owner in window `floor(tick / 200)`. Reported per game: value lost by each slot in the first 60, 120, 300 and 600 s; and over all windows containing a death of either side, the median of `|lost_0 - lost_1| / (lost_0 + lost_1)` (1 = one-sided window, 0 = even trade). Per faction: total value lost and value killed.

## Step 1 (what breaks)

A throwaway local branch (never pushed) = this branch plus `git cherry-pick 5155639`. The harness copy is taken before it is built, so the arms never see it. Run first the fixtures `P003CombatTests`, `MissingRosterTests`, `HeldOutTests`, `HarnessUnitTests`, `HarnessBatchTests`, the determinism and golden-hash fixtures, `FightSimTests` and the predictor tests; then the whole suite if time allows (it takes about 1 h 40 min alone). No expected value is edited. Each failing test is classified (a) pinned state hash, (b) pinned timing literal, (c) balance or predictor bar missed, (d) schema or validation rejection, (e) other.

## Not decided in advance by a bar

There is no decision rule. The report gives the tables, states which factions and unit types gain or lose and how sure the data is, lists what was not measured, and lists what would have to be re-pinned if the timing table were adopted.
