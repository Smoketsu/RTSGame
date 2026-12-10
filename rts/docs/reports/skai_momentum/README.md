<!-- rts/docs/reports/skai_momentum/README.md -->
<!-- Measurement of P-009's held option D (Skai Momentum damage_bonus_per_stack) and its neighbours: how Momentum behaves while a unit kites (code plus a traced fight), fight sweeps kiting off and on for six Momentum variants, and paired AI-game probes on the re-measure's seed 7701042219; scratch data only, nothing shipped changed. Summaries and small scripts only. Part of rts/docs/reports; the result is written up in rts/docs/proposals/P-009-skai-dominance.md revision 4. -->
# Skai Momentum: option D measured (10 Dec 2026)

Run on `main` at `00267c3` (no code or data change since the re-measure's `a348c6f`; `git diff --stat a348c6f HEAD -- rts/src/Sim rts/src/Ai rts/data rts/tools` is empty). Release build, .NET 8, 4 cores shared with another agent's jobs. **Nothing under `rts/src`, `rts/data` or `rts/tests` changed, and no bar or threshold.** Every variant is a scratch copy of `rts/data` with one or two numbers edited in `tuning/momentum.json`. Machine time about 2 h 40 min.

## 1. How Momentum works (code read, then traced)

Source: `rts/src/Sim/Factions/Skai/MomentumMechanic.cs`, `MomentumRates.cs`, spec `rts/docs/specs/momentum.md`, tuning `rts/data/tuning/momentum.json`.

- **Who:** every unit with speed above 0 whose owner's faction has `mechanic_id` `momentum` (Skai). Flyers too.
- **Gain:** one stack per 20 moving ticks (1 s), up to 5. "Moving" is `Unit.LastSelfMoveTick == tick`, set by `MovementSystem` whenever the unit walks toward its move target under its own order: a move order, an attack-move, **or `CombatSystem` chasing a target**. Pushes and landing do not count.
- **Hold and drain:** after the last moving tick the unit waits 30 ticks (1.5 s) with no loss, and the progress toward the next stack is kept during the wait. Then it loses one stack per 20 ticks (1 s).
- **Loss:** all stacks go at once when the unit is Grounded or Slowed.
- **Effect:** speed and outgoing damage are each multiplied by `1 + 0.04 x stacks` (up to x1.2 at 5 stacks). The damage factor is read when a hit resolves; stacks gained on tick t count from tick t + 1. The AI's own fight predictor (`Rts.Ai.FightSim`) reads the same tuning, so a Momentum change also changes what the AI predicts.
- **The kite rule reads base speed.** The AI's rule D.6.2 (`AiBrainFight.TryKite`) and the fight tool's copy (`FightRunner.Kite`) compare `Definition.SpeedTilesPerSecond`, so Momentum's speed bonus never decides **whether** a unit kites, only how fast it gets away.

**Does Momentum stay up while a unit kites? Yes (settled).** A kite step is a move order (3 tiles, about 0.9 s for a Windrunner), so it counts as moving. Between steps the unit stands to shoot for less than the 1.5 s drain delay, so no stack drains, and the gain progress carries over. Traced with a scratch copy of the fight tool that records each Momentum unit's stacks every tick (`trace_Program.cs.txt`; it reproduces the harness records exactly, for example `left1` 0.180 for `flat/1500/earth_ai_mix/skai_ai_mix` kite-on). Shipped data, army value 1500, fight settings `fire_faction.json` (off) and `fire_faction_kite.json` (on), the file's seed:

| Fight (1500) | Unit | Mean stacks when a hit lands, kite off | Kite on | Hits at 5 stacks, kite on |
| --- | --- | --- | --- | --- |
| `earth_ai_mix` vs `skai_ai_mix` | Windrunner | 0.81 | **3.19** | 50 of 156 |
| same | Talon Marksman | 0.30 | **3.55** | 60 of 128 |
| `fire_ai_mix` vs `skai_ai_mix` | Windrunner | 0.94 | 2.03 | 0 of 86 |
| same | Talon Marksman | 0.35 | 0.79 | 0 of 58 |
| `water_ai_mix` vs `skai_ai_mix` | Windrunner | 1.30 | 2.23 | 2 of 52 |
| same | Talon Marksman | 0.62 | 1.09 | 0 of 46 |
| Windrunner vs Bruiser | Windrunner | 0.46 | **3.65** | 216 of 490 |
| Talon vs Bruiser | Talon Marksman | 0.29 | **3.42** | 170 of 353 |
| Windrunner vs Slagfist | Windrunner | 0.79 | **3.64** | 141 of 318 |
| Windrunner vs Grasper | Windrunner | 0.76 | **3.65** | 147 of 326 |

Roc Riders and Stormcallers (not kiters) hit at 0.0 to 0.7 stacks either way. So in a stand-up fight Momentum is worth about +2 to +5 percent damage; a kiting Windrunner or Talon fights at about +14 percent damage and speed, with nearly half its hits at the full +20 percent. Against the Fire and Water mixes fewer units kite (their ranged units and the Skyburner do not trigger the rule), so stacks stay lower.

**Design-doc numbers.** The comments in `momentum.json` and spec 1 quote the Game Design Proposal (Factions / Skai Riders / Signature mechanic: Momentum): "one stack per second spent moving, up to 5 stacks. Each stack adds 4% speed and damage. Stacks start draining after 1.5 seconds standing still, and are lost entirely when the unit is Grounded or slowed." So `stack_gain_per_second` 1, `max_stacks` 5, `speed_bonus_per_stack` 0.04, **`damage_bonus_per_stack` 0.04**, `drain_delay_seconds` 1.5 and both loss switches are design-doc numbers (starting values for playtesting). Only `drain_stacks_per_second` 1 is a placeholder.

## 2. Variants

| Variant | `damage_bonus_per_stack` | `speed_bonus_per_stack` | Measured |
| --- | --- | --- | --- |
| shipped | 0.04 | 0.04 | fights; games = the committed re-measure records (re-run of 48 games identical) |
| D (P-009 option D) | 0.02 | 0.04 | fights; games 24 per cell |
| D1 | 0.01 | 0.04 | games 24 per versus-Skai cell (added after D and D2) |
| D2 (bound) | 0 | 0.04 | fights; games 72 per versus-Skai cell, 24 mirror |
| S | 0.04 | 0.02 | fights only |
| DS | 0.02 | 0.02 | fights only |

S and DS were not taken to games: in the kited fights halving the speed bonus moved Skai's mean margin by -0.005 (S) and added -0.005 to D (DS -0.023 against D's -0.018), and the kite rule reads base speed (section 1). Speed is not the lever, so the game budget went to D1 and to extending D2.

## 3. Commands

From the repository root; build once (`dotnet build rts/RtsGame.sln -c Release -v q`), then `--no-build`. `<S>` is the scratch folder, `data_<variant>` a copy of `rts/data` with the variant's values.

- Fights, both settings files as committed (the copy under each `data_<variant>/scripts/fights/` is byte-identical): `bash run_fights.sh <S> shipped D D2 S DS`, which runs `dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data <S>/data_<v> --fights --fight-settings <S>/data_<v>/scripts/fights/<fire_faction.json | fire_faction_kite.json> --out <S>/fights/<v>_<off|on>`. Seed: the files' own `base_seed` 20261118. Then `python3 analyze_fights.py <S>`.
- Games: `bash run_games.sh <S> <variant> <cell:games> ...`, which runs `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<S>/cache/<v> dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data <S>/data_<v> --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 7701042219 --jobs 4 --out <S>/games/<v>/<cell>_<n>`: the re-measure's command with only `--data` changed. Same base seed, so game g of a cell has the same derived seed and seat order as the re-measure's game g, and every comparison is paired game by game. No other seed was used. Then `python3 analyze_games.py <S> .`.
- Trace (section 1): `trace_Program.cs.txt` plus a copy of `rts/tools/BalanceHarness/FightRunner.cs` renamed `TraceRunner` with one line added after `sim.Step()` (`Hook?.Invoke(sim, t);`), compiled in a scratch project against the Release `Rts.Sim.dll`, `Rts.Ai.dll` and `Rts.Tools.BalanceHarness.dll`; run as `trace <data> <settings file> <fight id> ...`.

**Shipped control.** The shipped data re-run of `earth_vs_skai` and `fire_vs_skai`, games 0 to 23, equals the committed re-measure records in all 48 games (winner, end tick and state hash). The `skai_vs_water` and `skai_vs_skai` re-runs were stopped to save time; the shipped column below is the committed re-measure records for the same game indices.

## 4. Fights: margin of each faction's AI mix and main pairs against Skai, kiting off / on

Margin = the non-Skai side's value left minus Skai's, mean of both seats; positive means the non-Skai side wins. Kite on = `fire_faction_kite.json` (Windrunner and Talon kite).

| Value | Mix vs `skai_ai_mix` | shipped | D (0.02) | D2 (0) | S (speed 0.02) | DS |
| --- | --- | --- | --- | --- | --- | --- |
| 750 | `earth_ai_mix` | +0.778 / +0.605 | +0.775 / +0.657 | +0.784 / +0.681 | +0.771 / +0.600 | +0.776 / +0.619 |
| 750 | `fire_ai_mix` | +0.790 / +0.691 | +0.792 / +0.690 | +0.794 / +0.673 | +0.808 / +0.690 | +0.809 / +0.702 |
| 750 | `water_ai_mix` | +0.702 / +0.426 | +0.702 / +0.465 | +0.702 / +0.419 | +0.696 / +0.472 | +0.696 / +0.478 |
| 1200 | `earth_ai_mix` | +0.778 / +0.605 | +0.775 / +0.657 | +0.784 / +0.681 | +0.771 / +0.600 | +0.776 / +0.619 |
| 1200 | `fire_ai_mix` | +0.790 / +0.691 | +0.792 / +0.690 | +0.794 / +0.673 | +0.808 / +0.690 | +0.809 / +0.702 |
| 1200 | `water_ai_mix` | +0.906 / +0.734 | +0.907 / +0.726 | +0.908 / +0.742 | +0.906 / +0.790 | +0.907 / +0.798 |
| 1500 | `earth_ai_mix` | +0.308 / **-0.287** | +0.302 / **-0.116** | +0.326 / +0.056 | +0.314 / **-0.250** | +0.331 / **-0.054** |
| 1500 | `fire_ai_mix` | +0.336 / +0.218 | +0.407 / +0.103 | +0.430 / +0.221 | +0.395 / **-0.138** | +0.400 / **-0.001** |
| 1500 | `water_ai_mix` | +0.684 / +0.562 | +0.678 / +0.485 | +0.679 / +0.579 | +0.684 / +0.496 | +0.679 / +0.514 |

Single-unit pairs at 1500 (non-Skai view, off / on). Only melee targets are kited, so the ranged pairs read the same off and on.

| Skai unit | Other | shipped | D | D2 | S | DS |
| --- | --- | --- | --- | --- | --- | --- |
| Windrunner | Bruiser | +0.494 / -0.603 | +0.494 / -0.560 | +0.514 / -0.421 | +0.494 / -0.560 | +0.486 / -0.596 |
| Windrunner | Slagfist | +0.540 / -0.382 | +0.564 / -0.378 | +0.564 / -0.354 | +0.529 / -0.388 | +0.546 / -0.380 |
| Windrunner | Grasper | +0.603 / -0.415 | +0.611 / -0.415 | +0.615 / -0.305 | +0.599 / -0.395 | +0.599 / -0.315 |
| Windrunner | Lancer | +0.198 | +0.246 | +0.323 | +0.236 | +0.335 |
| Windrunner | Skyburner | -0.436 | -0.407 | -0.407 | -0.488 | -0.436 |
| Windrunner | Ember Slinger | +0.229 | +0.289 | +0.284 | +0.226 | +0.302 |
| Windrunner | Ink Lobber | +0.361 | +0.367 | +0.438 | +0.408 | +0.423 |
| Talon | Bruiser | +0.479 / -0.593 | +0.490 / -0.580 | +0.505 / -0.453 | +0.479 / -0.584 | +0.478 / -0.510 |
| Talon | Slagfist | +0.508 / -0.498 | +0.522 / -0.435 | +0.532 / -0.384 | +0.511 / -0.641 | +0.526 / -0.537 |
| Talon | Grasper | +0.565 / -0.497 | +0.565 / -0.478 | +0.577 / -0.467 | +0.563 / -0.400 | +0.563 / -0.298 |
| Talon | Lancer | +0.253 | +0.317 | +0.318 | +0.287 | +0.341 |
| Talon | Skyburner | -0.400 | -0.360 | -0.360 | -0.340 | -0.347 |
| Talon | Ink Lobber | +0.191 | +0.374 | +0.478 | +0.396 | +0.416 |
| Roc Rider | Lancer | +0.339 | +0.344 | +0.439 | +0.271 | +0.306 |
| Roc Rider | Skyburner | +0.304 | +0.304 | +0.305 | +0.340 | +0.340 |

All 228 cross-faction fights with a Skai side at 1500 (both seats):

| Variant | Skai mean margin, kite off | Kite on | Skai wins of 228, off / on | Winner flips against shipped, kite on (to Skai / away) |
| --- | --- | --- | --- | --- |
| shipped | +0.006 | **+0.110** | 99 / 120 | - |
| D | -0.009 | +0.092 | 99 / 118 | 2 / 4 |
| D2 | -0.023 | +0.065 | 98 / 113 | 0 / 7 |
| S | -0.000 | +0.105 | 95 / 119 | 3 / 4 |
| DS | -0.012 | +0.087 | 95 / 116 | 2 / 6 |

Readings: kiting is worth +0.104 to Skai's mean margin; removing Momentum damage entirely (D2) takes back 0.045 of it, D takes 0.018, the speed half 0.005. **Every kited melee pair stays a clear Skai win even with no Momentum damage** (Windrunner against Bruiser -0.42, Talon against Slagfist -0.38): the kite itself, not Momentum, wins those fights. The 750 and 1200 rows read the same for Earth and Fire (as `fight_kite` noted). The sweep's own design-rule checks pass and fail identically in every variant (3 of 8; `fire_faction.json` is the reduced F-M settings file, not the canonical one).

## 5. AI games, paired with the re-measure (base seed 7701042219)

Wins of the non-Skai faction (slot 0 in the mirror); "shipped" is the committed re-measure record of the same games. Flips are from the non-Skai side: lost to won / won to lost. Army supply is the median `army_supply[1]` (300 s) over slot-games still running. Rocs trained per Skai slot-game from the records.

| Variant | Cell | Games | Wins (Wilson 95 %) | Shipped, same games | Flips | Sign test p | Median end tick (shipped) | Army 300 s non-Skai / Skai (shipped) | Rocs trained (shipped) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| D | earth_vs_skai | 24 | 1 (0.7 to 20.2) | 0 | 1 / 0 | 1.0 | 11888 (11013.5) | 18 / 29 (16 / 30.5) | 19.7 (17.7) |
| D | fire_vs_skai | 24 | 2 (2.3 to 25.8) | 2 | 2 / 2 | 1.0 | 13558.5 (11774.5) | 21 / 29 (21 / 28.5) | 23.7 (22.7) |
| D | skai_vs_water | 24 | 2 (2.3 to 25.8) | 0 | 2 / 0 | 0.5 | 12255.5 (12803) | 24.5 / 32 (22.5 / 32) | 24.3 (24.9) |
| D | skai_vs_skai | 24 | slot 0: 15 (42.7 to 78.8) | 12 | 6 / 3 | 0.51 | 12195 (12310) | 28 / 25 (26.5 / 25) | 20.8 (21.3) |
| D1 | earth_vs_skai | 24 | 0 (0.0 to 13.8) | 0 | 0 / 0 | - | 12032.5 (11013.5) | 18 / 30 (16 / 30.5) | 21.3 (17.7) |
| D1 | fire_vs_skai | 24 | 6 (12.0 to 44.9) | 2 | 6 / 2 | 0.29 | 12334 (11774.5) | 22 / 27 (21 / 28.5) | 22.3 (22.7) |
| D1 | skai_vs_water | 24 | 4 (6.7 to 35.9) | 0 | 4 / 0 | 0.13 | 14042 (12803) | 24 / 32 (22.5 / 32) | 29.9 (24.9) |
| D2 | earth_vs_skai | 72 | **13** (10.9 to 28.5) | 0 | 13 / 0 | 0.0002 | 13056.5 (11188.5) | 20 / 30 (17 / 30) | 25.0 (17.4) |
| D2 | fire_vs_skai | 72 | **26** (26.0 to 47.6) | 9 | 22 / 5 | 0.0015 | 12007.5 (11506.5) | 24 / 29 (22 / 29) | 21.9 (20.3) |
| D2 | skai_vs_water | 72 | **9** (6.7 to 22.1) | 4 | 9 / 4 | 0.27 | 13396 (12070.5) | 24.5 / 32 (21.5 / 32) | 28.3 (26.0) |
| D2 | skai_vs_skai | 24 | slot 0: 11 (27.9 to 64.9) | 12 | 3 / 4 | 1.0 | 11147 (12310) | 25 / 25.5 (26.5 / 25) | 19.6 (21.3) |

The first 24 games of each D2 cell read: Earth 6, Fire 8, Water 4 (shipped 0, 2, 0).

**Roc Riders lost** come only from traced re-plays (`--trace`), which were run for the shipped games only (re-measure `rejected_<cell>.jsonl`): per Skai slot-game, games 0 to 23 / all 72: Earth cell 5.6 / 5.3, Fire cell 12.3 / 10.3, Water cell 13.5 / 15.4, mirror 14.6 / 14.6. Not measured for any variant.

## 6. Reading

- **Halving Momentum damage (option D, 0.02) is not enough.** Paired on the same 24 games it turned 1 Earth game, 2 Water games and 2 Fire games each way; no cell moves toward 12 of 72. 0.01 (D1) moved Fire (6 of 24) and Water (4 of 24) but not Earth (0 of 24).
- **Even removing Momentum damage (D2, 0) does not bring every cell into 12 to 60 of 72.** It moves Earth and Fire: Earth 13 of 72 (1 over the floor of 12), Fire 26 of 72, but Water only 9 of 72 (shipped 4; 9 flips to a win, 4 to a loss, p 0.27), **below the floor of 12**. No cell went to the other side (none above 60). The Skai mirror stayed decided and even (11 of 24, 0 undecided). Games got longer against Earth and Water and the non-Skai army at 300 s rose by 2 to 3 supply; Skai trained more Rocs (Earth cell 17.4 to 25.0 per game), the later-game unit it reaches when the early push no longer ends the game.
- **Momentum damage is a real share of Skai's AI dominance but not its root.** The fights say the kite wins melee pairs without any Momentum damage; the games say Momentum damage adds a margin on top of the kite that is worth about a dozen Earth games and a dozen-plus Fire games in 72, and a handful of Water games. D2 is the bound of this lever, not a fine adjustment, and the response is not linear (0.02 did nothing measurable, 0.01 moved Fire, only 0 moved Earth).
- **Smallest change per cell (from these games).** Earth: 0 (D2); neither 0.02 nor 0.01 won a game in 24. Fire: 0.01 already reads 6 of 24 (18 of 72 if it held; not extended), 0 reads 26 of 72. Water: no Momentum damage value reaches 12 of 72; the bound gives 9. **So no Momentum damage number brings all three versus-Skai cells into 12 to 60 of 72**, and the value that comes closest (0) deletes half of a design-doc mechanic.
- **Optimism.** D1 and the choice to extend D2 were made after seeing the first 24 games of the same seed, and the 72-game D2 cells include those 24 games. A value picked and measured on the same games reads better than it will on fresh ones; Earth's 13 of 72 sits one game above the floor and could easily land below 12 on a fresh seed.

## Not checked

- S and DS in games (fights only; section 2 says why).
- D and D1 beyond 24 games; D1 in the mirror.
- Roc Riders lost for any variant (needs a traced re-play of every game); trained counts only.
- The shipped re-run of `skai_vs_water` and `skai_vs_skai` (stopped; 48 of 48 games of the other two cells were identical).
- Any fresh seed: every game here is a game of the re-measure (seed 7701042219), by design.
- `earth_vs_water`, `fire_vs_water`, `earth_vs_fire` and the other mirrors (Momentum is Skai-only, so they cannot change except through the data digest, which changes hashes but not play).
- The full fight sweep, HQ-floor bars, the response suite, `dotnet test`, and which pins move (listed from the code in P-009 revision 4, not run).
- A drain-rate or drain-delay variant, a cap on stacks, and rule changes such as "kite steps do not build stacks" (not numbers in this option).
- Any map other than `prototype_1v1`.

## Files

`run_fights.sh`, `run_games.sh`, `analyze_fights.py`, `analyze_games.py`, `trace_Program.cs.txt`, this README. Raw records stay in the scratch folder.
