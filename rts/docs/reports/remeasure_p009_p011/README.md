<!-- rts/docs/reports/remeasure_p009_p011/README.md -->
<!-- Re-measurement after P-009 (towers, build-order tower, kite factor) and P-011 (Earth Guardian caster 32/1, openings 70/0/30): ten --balance cells on base seed 7701042219 with the seed-freshness evidence, per-cell tables with the previous measurement, the acceptance bars of P-009 section 9, P-011 R-1 to R-7 and fire_faction.md FB-7 to FB-11, design findings and what was not checked. Measurement only; part of rts/docs/reports/remeasure_p009_p011. -->
# Re-measure after P-009 and P-011 (4 Dec 2026)

Run on `main` at `a348c6f` (head "Merge P-009 towers and kite-aware AI, P-011 Earth AI plan; every hash re-pinned"), Release build, .NET 8, 4 cores. Branch `review/remeasure-p009`. **No code, data, test, bar or threshold changed; nothing tuned.** `aggressive_s5` plays both slots on `prototype_1v1`, factions swap seats on odd games. Machine time about 2 h 45 min (batches 1 h 25 min, traced replays the rest). Every planned cell ran; none is skipped.

## Seed

Base seed **7701042219**, one seed for every cell, each cell run once.

- **Freshness of derived game seeds.** `seedcheck/SeedFreshness.cs.txt` (scratch C# program that compiles the real `rts/tools/BalanceHarness/SeedDerivation.cs`, calls `SeedDerivation.GameSeed(base, "prototype_1v1", matchup, g)`) computes the 72 (or 24) derived seeds of every cell and compares them with the derived seeds of the same matchup under each spent base seed 5551, 20261117, 20261127, 20261201, 20261203, 20261205, 20261207, 20261209, 20261211, 20261213, 31337, 8086, 6150241, 20261026, 20261118 for game indices 0 to 255. Output `seedcheck/output.txt`: **0 overlaps in all ten cells**, every cell's derived seeds distinct. Positive control (same program): base 20261207 against 20261205 on `earth_vs_skai` shares 72 of 72 derived seeds, so the comparison does detect replays.
- **Seed text on origin.** `git fetch -q origin`, then `git grep -l 7701042219 $(git for-each-ref --format='%(refname)' refs/remotes/origin)` printed nothing before the first run (positive control: the spent seed 20261211 matched 53 refs). **Afterwards the seed does appear on `origin/main`**: a commit "Checkpoint (in progress): re-measurement records after P-009 and P-011" (`e2ba6fa`, not made by a command of this task; it holds partial `earth_vs_skai` records, the first logs and an early `analyze.py`) was pushed to `main` during the run. It is this run's own output, not a spent use of the seed. Branch `review/remeasure-p009` contains it as an ancestor.
- It is none of 20261128, 20261219, 20261223.

## Commands

From the repository root, Release build (`dotnet build rts/RtsGame.sln -c Release -v q` once; no `dotnet test`), then `--no-build`.

- Cells: `bash rts/docs/reports/remeasure_p009_p011/run_cells.sh <scratch cache> <cell:games> ...`, which for each cell runs `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<scratch> dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 7701042219 --jobs 4 --out rts/docs/reports/remeasure_p009_p011/<cell>` (the form of `ai_abilities_am` and `fire_fm`). Group 1: `earth_vs_skai:72 fire_vs_skai:72 skai_vs_water:72` (330, 353, 1028 s). Group 2: `earth_vs_water:72 fire_vs_water:72 earth_vs_fire:72` (1132, 1045, 370 s). Group 3: `earth_vs_earth:24 fire_vs_fire:24 skai_vs_skai:24 water_vs_water:24` (155, 145, 140, 447 s). Logs `log_<cell>.txt`.
- Rejected commands, towers and losses: the batch records do not hold them, so `python3 rts/docs/reports/remeasure_p009_p011/rej2.py rts/docs/reports/remeasure_p009_p011 7701042219 <scratch> <cell:games> ...` re-plays every game with `--trace --seed 7701042219 --game <g> --profile-a aggressive_s5 --profile-b aggressive_s5 --max-game-seconds 2400` (same seed derivation as `--balance`; `rej.py` of `ai_abilities_am` extended). It reads the trace's "commands rejected, whole game" line, the `done=` (structures standing) and `lost=` fields of every 30 s line. **The winner of all 528 re-played games equals the batch record (0 mismatches; `analysis_out.txt`, last section).** Output `rejected_<cell>.jsonl`.
- Analysis, run in this folder: `python3 analyze.py > analysis_out.txt` (tables and bars; the previous measurements are computed by the same code from the old `balance.jsonl` files), `python3 mwu.py > mwu_out.txt` (unpaired Mann-Whitney substitute for the paired P-009 tests).
- Definitions: **towers built by 300 s** = static defences standing at the last 30 s sample at or before 300 s plus those lost up to then (Perch Tower, Brazier, Coral Turret, Gravity Spire; from the trace). Roc Riders lost, per Skai slot, over the whole game (trace `lost=`). Army supply at 300 s and 450 s is the record's `army_supply[1]` and `[2]` (median over slot-games that were still running). Anti-air share = (Ember Slinger + Skyburner) / Fire combat units trained. Wilson intervals are 95 percent, for the first-named faction (slot 0 in a mirror).

## Cells (first-named side's wins; previous measurement in brackets, unpaired: other seeds)

Previous: Earth cells `ai_abilities_am` (A-M; `earth_first` E-M where noted), Fire cells and `earth_vs_fire` `fire_fm`, `skai_vs_water` `ai_water_fixes/self_s5` (seed 20261213), Skai and Water mirrors `roster_numbers_2/mirrors_after`. No cell has an undecided game, now or before.

| Cell | Games | Wins of first side (Wilson 95 %) | Previous | Median end tick (previous) | Undecided |
| --- | --- | --- | --- | --- | --- |
| earth_vs_skai | 72 | Earth **0** (0.0 to 5.1) | 0 (E-M 0) | 11188.5 (10296) | 0 |
| fire_vs_skai | 72 | Fire **9** (6.7 to 22.1) | 5 | 11506.5 (10741.5) | 0 |
| skai_vs_water | 72 | Skai **68** (86.6 to 97.8); Water 4 | 72 | 12070.5 (10346) | 0 |
| earth_vs_water | 72 | Earth **48** (55.2 to 76.5) | 38 (E-M 66) | 11923 (11843) | 0 |
| fire_vs_water | 72 | Fire **67** (84.8 to 97.0) | 71 | 11005.5 (11225.5) | 0 |
| earth_vs_fire | 72 | Earth **37** (40.1 to 62.6); Fire 35 | 16 | 11477.5 (11669) | 0 |
| earth_vs_earth | 24 | slot 0 **7** (14.9 to 49.2) | 12 (E-M 7) | 12700 (12216.5) | 0 |
| fire_vs_fire | 24 | slot 0 **13** (35.1 to 72.1) | 13 | 11257.5 (11241) | 0 |
| skai_vs_skai | 24 | slot 0 **12** (31.4 to 68.6) | 16 | 12310 (11144.5) | 0 |
| water_vs_water | 24 | slot 0 **15** (42.7 to 78.8) | 11 | 12037 (13303) | 0 |

### Army supply, workers lost, towers (medians; towers: mean, median)

Army supply at 300 s / 450 s; workers lost (pre-overrun in brackets). Previous values in the second line of each row where the old record has them (towers are not in old records).

| Cell, side | Army 300 s / 450 s | Workers lost (pre-overrun) | Towers built by 300 s |
| --- | --- | --- | --- |
| earth_vs_skai, Earth | 17 / 18 (prev 12 / 17) | 35 (9) (prev 26.5 (6)) | 1.17, 1 |
| earth_vs_skai, Skai | 30 / 60 (prev 33 / 64) | 3 (2) (prev 1 (1)) | 1.90, 2 |
| fire_vs_skai, Fire | 22 / 32 (prev 18 / 29) | 27 (9) (prev 24 (9.5)) | 1.21, 1 |
| fire_vs_skai, Skai | 29 / 52 (prev 29.5 / 56) | 2 (2) (prev 3.5 (2)) | 1.97, 2 |
| skai_vs_water, Skai | 32 / 60 (prev 33 / 67) | 3 (3) (prev 2 (2)) | 1.57, 1 |
| skai_vs_water, Water | 21.5 / 14 (prev 28 / 12) | 31 (4) (prev 34 (5)) | 1.83, 2 |
| earth_vs_water, Earth | 30 / 52 (prev 28 / 50.5) | 13.5 (5.5) (prev 14.5 (5)) | 1.62, 2 |
| earth_vs_water, Water | 32 / 43 (prev 35 / 50.5) | 16 (2) (prev 12 (4)) | 1.86, 2 |
| fire_vs_water, Fire | 33 / 64 (prev 38 / 67.5) | 9.5 (6) (prev 8.5 (5)) | 1.67, 2 |
| fire_vs_water, Water | 28 / 29 (prev 28 / 32) | 20 (3.5) (prev 26 (4.5)) | 1.97, 2 |
| earth_vs_fire, Earth | 29 / 44 (prev 24 / 34) | 16 (5) (prev 23.5 (5)) | 1.76, 2 |
| earth_vs_fire, Fire | 36 / 56 (prev 38 / 65) | 12.5 (5) (prev 7 (4)) | 1.90, 2 |
| earth_vs_earth, slot 0 / slot 1 | 28 / 41.5 and 34 / 60 (prev 32 / 52.5 and 29 / 57) | 24 (3) and 10.5 (5.5) (prev 20.5 and 15) | 1.96, 2 and 2.00, 2 |
| fire_vs_fire, slot 0 / slot 1 | 30 / 48 and 34 / 43 (prev 32 / 56 and 28 / 47) | 14.5 (4.5) and 17 (5) (prev 16 and 18.5) | 1.71, 2 and 1.79, 2 |
| skai_vs_skai, slot 0 / slot 1 | 26.5 / 41.5 and 25 / 47 (prev 26 / 40 and 27 / 30) | 15.5 (5) and 17.5 (4.5) (prev 10 and 19.5) | 1.54, 2 and 1.50, 1.5 |
| water_vs_water, slot 0 / slot 1 | 31.5 / 47 and 29.5 / 43 (prev 33 / 54.5 and 34 / 54.5) | 10 (2.5) and 17 (1.5) (prev 14.5 and 12.5) | 1.46, 1 and 1.50, 1.5 |

No slot-game in any cell had zero towers by 300 s.

### Faction detail

| Quantity | Value (previous) |
| --- | --- |
| **Roc Riders**, earth_vs_skai (Skai slot) | trained 17.4 per game (1254 in 72), lost 5.3 per game (381); trained prev 15.1 |
| Roc Riders, fire_vs_skai | trained 20.3 per game (1463), lost 10.3 (744); prev 16.9 trained |
| Roc Riders, skai_vs_water | trained 26.0 per game (1872), lost 15.4 (1106); prev 14.3 trained |
| Roc Riders, skai_vs_skai | slot 0 trained 21.1 (506), lost 15.6 (374); slot 1 trained 21.5 (515), lost 13.5 (325); prev 17.7 and 18.0 trained |
| **Earth** in earth_vs_skai | Guardians trained 0.65 per game, in 28 of 72 games (prev 2.35, 50); `raise_ground` 0.58 per game, in 27 games (prev 2.40, 50); `recast` 1.15, 43 games (prev 2.33, 47); grounding casts 2.86, 62 games (prev 3.50, 67); Forge Rings at 300 s 3.90 (prev 3.54) |
| Earth in earth_vs_water | Guardians 1.86, 72 games (prev 4.86); raises 1.61, 69 games (prev 5.19, 72); recast 0; grounding 0; Forge Rings 4.82 (prev 4.14) |
| Earth in earth_vs_fire | Guardians 1.82, 72 games (prev 4.18); raises 1.56, 66 games (prev 4.01, 72); recast 0; grounding 0; Forge Rings 4.78 |
| Earth in earth_vs_earth (per slot) | Guardians 1.96 and 2.42, 24 games each; raises 2.00 (23 games) and 1.79 (20); recast 0; grounding 0; Forge Rings 4.33 and 5.00 |
| Earth openings drawn (wins) | vs Skai: standard 50 (0), siege 22 (0). vs Water: standard 45 (36), siege 27 (12). vs Fire: standard 53 (34), siege 19 (3). Mirror slot 0: standard 18 (5), siege 6 (2); slot 1: standard 18 (14), siege 6 (3). `earth_guardian_line` is never drawn (weight 0) |
| **Fire** openings drawn (wins) | vs Skai: standard 36 (3), pressure 13 (2), artillery tech 23 (4). vs Water: standard 26 (26), pressure 23 (23), artillery tech 23 (18). vs Earth: standard 31 (18), pressure 23 (11), artillery tech 18 (6). Mirror slot 0: standard 10 (3), pressure 8 (6), artillery 6 (4); slot 1: standard 9 (4), pressure 9 (4), artillery 6 (3) |
| Fire Burnout casts per Fire slot-game (mean, median, min) | vs Skai 64.9, 68.5, 23 (prev 61.0, 60, 23); vs Water 73.0, 66, 42 (prev 74.8, 71, 48); vs Earth 78.9, 76.5, 33; mirror 78.8 / 77.3, 74 / 73, 51 / 49 |
| Fire anti-air share | vs Skai 0.789 (prev 0.781); vs Water 0.748 (prev 0.652); vs Earth 0.777; mirror 0.783 and 0.800 |

### Rejected commands by reason (traced re-play, per slot-games)

| Cell | First side | Other side |
| --- | --- | --- |
| earth_vs_skai | Earth: `tile_occupied` 2 | Skai: none |
| fire_vs_skai | Fire: `tile_blocked` 3, `tile_occupied` 2 | Skai: `field_depleted` 70, `tile_blocked` 3 |
| skai_vs_water | Skai: `field_depleted` 40, `tile_blocked` 9, `tile_occupied` 1 | Water: **`field_depleted` 1741**, `tile_blocked` 3, `tile_occupied` 1 |
| earth_vs_water | Earth: `tile_blocked` 5, `tile_occupied` 1 | Water: `tile_blocked` 2, `tile_occupied` 1 |
| fire_vs_water | Fire: `field_depleted` 262, `tile_blocked` 5 | Water: **`field_depleted` 1510**, `tile_blocked` 4, `tile_occupied` 1 |
| earth_vs_fire | Earth: `field_depleted` 56, `tile_blocked` 4, `tile_occupied` 2 | Fire: `field_depleted` 56, `tile_blocked` 2, `tile_occupied` 3 |
| earth_vs_earth | slot 0: `tile_blocked` 3, `tile_occupied` 1 | slot 1: `tile_blocked` 6, `tile_occupied` 5 |
| fire_vs_fire | slot 0: `not_near_resources` 69 (all in game 0), `tile_blocked` 4 | slot 1: `tile_blocked` 1, `tile_occupied` 1 |
| skai_vs_skai | slot 0: `field_depleted` 350, `tile_blocked` 2 | slot 1: `field_depleted` 232, `tile_blocked` 2, `tile_occupied` 1 |
| water_vs_water | slot 0: `tile_blocked` 1 | slot 1: `tile_blocked` 1, `tile_occupied` 2 |

No ability command (`raise_ground`, `recast_unit`, `cast_grounding`, Burnout) was rejected in any game; the word `insufficient_health` appears in no traced game of any cell.

## Bars (as written; measured, threshold, result)

### P-009 section 9

The section asks for a paired design (candidate data and profile against current, `--paired-faction`, 72 cross pairs, sign test at 0.05). **No paired run was made**: there is no pre-change build in this task and code and data were not to change. The unpaired comparison against the last committed cells is given instead (Mann-Whitney, `mwu_out.txt`), so PE-1 and PE-2 are **not measured as written**; the direction is shown, not a pass or fail of the sign test.

| ID | Bar | Measured (now against previous, unpaired) | Result |
| --- | --- | --- | --- |
| PE-1 | non-Skai own army supply at 300 s BETTER in `skai_vs_water` and in at least one of `earth_vs_skai`, `fire_vs_skai` | Water 21.5 against 28 (p < 0.0001, **worse**); Earth 17 against 12 (p 0.13); Fire 22 against 18 (p 0.33) | **Not measured as written.** Unpaired direction: fails in the Water cell (significantly worse), better but not significant in the other two |
| PE-2 | game length (`end_tick`) BETTER in all three Skai cells | Earth 11188.5 against 10296 (p 0.017); Fire 11506.5 against 10741.5 (p 0.026); Water 12070.5 against 10346 (p < 0.0001) | **Not measured as written.** Unpaired direction: longer in all three, significant in all three |
| PF-1 | defender's workers killed by Skai flyers BETTER in all three Skai cells | needs the not-yet-built kill-attribution counter | **Unmeasurable** |
| PF-2 | Roc Riders lost per Skai assault on a base with at least one complete tower | same counter. Information only: Roc Riders lost per Skai slot-game 5.3 (Earth cell), 10.3 (Fire cell), 15.4 (Water cell), 14.6 (mirror, both slots), whole game | **Unmeasurable** |
| PE-3 | (aim, reported) non-Skai wins against Skai | Earth **0** of 72 (prev 0), Fire **9** of 72 (prev 5), Water **4** of 72 (prev 0) | reported |
| Guard | `earth_vs_water` Earth wins 24 to 60 of 72 | **48** | **PASS** |
| Guard | `fire_vs_water` Fire wins not above 71 | **67** | **PASS** |
| Guard | `fire_vs_fire` and `earth_vs_earth` seat shares inside 0.25 to 0.75 | fire_vs_fire 13 of 24 = **0.542**; earth_vs_earth 7 of 24 = **0.292** | **PASS** (Earth mirror 0.042 above the floor) |
| Guard | full fight sweep reproduces (0 records differ); HQ-floor bars unchanged | not run | **Not checked** |
| Guard | response suite not worse than today | not run (no `dotnet test`) | **Not checked** |
| Guard | median towers per slot-game at 300 s reported for every cell, expect at least 1 | medians 1 to 2 in every cell, lowest medians 1 (Earth in earth_vs_skai, Fire in fire_vs_skai, Skai in skai_vs_water, slot 0 of the Water mirror); means 1.17 to 2.00; no slot-game with 0 | **PASS** (table above) |

### P-011 R-1 to R-7

| ID | Bar | Measured | Result |
| --- | --- | --- | --- |
| R-1 | `earth_vs_water` Earth wins at least 47 of 72 | **48** | **PASS** (1 over) |
| R-2 | Earth army supply at 450 s against Water, median, at least 53 | **52.0** | **FAIL** (1 under) |
| R-3 | Forge Rings at 300 s against Water, mean, at least 4.8 | **4.82** (record `producers[1]`, mean over Earth slot-games) | **PASS** (0.02 over) |
| R-4 | `raise_ground` at least once in at least 56 of 72 Water-cell games | **69** | **PASS** |
| R-5 | `earth_vs_skai` Earth army supply at 300 s, median, at least 12 | **17** | **PASS** |
| R-6 | mirror slot 0 wins 7 to 17 of 24 | **7** | **PASS** (on the lower edge) |
| R-7 | U-3 and U-4 of the abilities spec still pass | U-3: recast in **43** of 72 Skai-cell games (at least 36), 0 recasts in the Water cell and 0 in the mirror; U-4: Gravity Spire completed in 72 of 72, grounding cast in 62 (**0.861**, at least 0.75) | **PASS** |

Result: 6 pass (R-1, R-3, R-4, R-5, R-6, R-7), 1 fails (R-2). R-1, R-3 and R-6 pass by the smallest possible margin (1 win, 0.02 rings, 0 wins).

### Fire bars FB-7 to FB-11 (`rts/docs/specs/fire_faction.md`)

| ID | Bar | Measured | Result |
| --- | --- | --- | --- |
| FB-7 | `fire_vs_skai`: anti-air share summed at least 0.35 and at least 0.25 in at least 60 of 72 games | **0.789**; 72 of 72 games at or above 0.25 | **PASS** |
| FB-8 | `fire_vs_skai`: median Fire `worker_losses` at most 16 and median pre-overrun at most 4 | median **27.0** and **9.0** | **FAIL** (both; prev 24 and 9.5) |
| FB-9 | Fire wins 12 to 60 of 72 in `fire_vs_skai` and in `fire_vs_water` | Skai cell **9** (too low); Water cell **67** (too high) | **FAIL** (both; prev 5 and 71) |
| FB-10 | each of three openings drawn in at least 10 of 72 games, at least 0.9 distinct play signatures, in both cells | Skai: 36, 23, 13; Water: 26, 23, 23; signatures 72 of 72 in both (1.000) | **PASS** (pressure opening 13 in the Skai cell, 3 over) |
| FB-11 | Burnout use share at least 0.9, median casts at least 3, no `insufficient_health` rejection, in both cells | use share 1.000 in both; median casts **68.5** and **66**; no `insufficient_health` | **PASS** |

Result: 3 pass (FB-7, FB-10, FB-11), 2 fail (FB-8, FB-9). FB-1 to FB-6 are fight-tool bars and were not part of this task.

## Findings (design; separate from the failures above)

- **P-009 did not change who wins, as its probe predicted, but one cell moved.** Earth stays 0 of 72 against Skai, Fire 9 of 72 (from 5), and Water wins 4 of 72 (Wilson 2.2 to 13.4); the earlier `aggressive_s5` cells under `reports/` list 0 of 72 for Water, the `ai_kite` candidate 3. Skai games are longer in all three cells (Mann-Whitney p under 0.03). Unpaired, Water's army at 300 s is lower (21.5 against 28) and Water loses 31 workers (median) against Skai.
- **Roc losses grow with the target's towers.** Skai loses 0.30 Rocs per Roc trained against Earth, 0.51 against Fire and 0.59 against Water, and 0.68 in its own mirror (trained 21.1 and 21.5; lost 15.6 and 13.5 per slot-game); earlier cells recorded no Roc losses to compare. This is information for PF-2, which needs the attribution counter to be stated properly.
- **The AI does build the tower.** Every slot-game in all ten cells has at least one tower by 300 s (medians 1 to 2), so the P-009 build-order tower fires in every game. Earth and Fire build fewer against Skai (1.17, 1.21) than elsewhere (1.5 to 2.0).
- **Earth against Skai uses its abilities in fewer games than in A-M.** Guardians in 28 of 72 games against 50, raises in 27 against 50. The Guardian caster at 32 army supply (P-011 O-1) is reached less often because Earth's army against Skai is small (17 supply at 450 s) and the games are over by 450 s. Recast (43 games) and grounding (62) held. In the Water and Fire cells Guardians come in all 72 games, but 1.8 to 1.9 per game against 4.2 to 4.9 before (max 1). This is the O-1 design working as intended; the Guardian share of Earth's army fell with it.
- **R-2 misses by one supply and R-1 passes by one win**: Earth against Water is at the P-011 forecast's lower edge (arm I of the P-011 ablation measured 52 of 72 on the A-M seed; this seed gives 48). The two runs use different seeds and are not paired.
- **Earth against Fire improved** from 16 to 37 of 72 (Wilson 14.2 to 33.1 before, 40.1 to 62.6 now): Earth now loses 16 workers against 23.5 and holds 44 supply at 450 s against 34. Fire against Water fell from 71 to 67 of 72 but is still above FB-9's cap of 60.
- **Fire against Skai: the failure pattern did not move.** Fire's workers lost, 27 median (9 before the overrun), are as high as in F-M (24 and 9.5); the army at 450 s is 32 against 29. Anti-air share is 0.789, so FB-7 still says the mix can hit air.
- **Water's `field_depleted` rejections are large**: 1741 in `skai_vs_water` (7 games with any), 1510 in `fire_vs_water`, against 855 (`earth_vs_water`, A-M) and 0 (`fire_vs_water`, F-M). Fire has 262 in `fire_vs_water` and 56 in `earth_vs_fire`; Earth 56; Skai 350 and 232 in its mirror and 70 in the Fire cell. The Fire mirror also shows one game with 69 `not_near_resources` rejections (game 0, slot 0), a reason not seen in the earlier reports. These are gather or build orders the simulation refused; cause not looked into.
- **Skai mirror**: slot 0 wins 12 of 24 (from 16); median end tick 12310 (from 11144.5). **Water mirror**: 15 of 24 (from 11); median end tick 12037 (from 13303).

## Not checked

- The paired sign tests of PE-1 and PE-2 (no pre-change build in this task); only the unpaired substitute.
- PF-1 and PF-2 (kill-attribution counter not built); the Roc losses are whole-game counts, not per assault and not near a tower.
- The fight sweep (0 records differ; HQ-floor bars), the response suite and `dotnet test` (not run).
- Fight-tool bars FB-1 to FB-6.
- Whether Guardians die in fights or to raids, where raises land, kite and per-weapon counters (not in records or traces).
- "Towers built by 300 s" is standing at the last 30 s sample plus lost by then; a tower is counted once whether or not it later died, but a tower still under construction at the sample is not counted.
- Any map other than `prototype_1v1`; any seed other than 7701042219 (each cell once).
- Why Water wins 4 games and why it makes so many depleted-field gathers.

## Files

`earth_vs_skai/`, `fire_vs_skai/`, `skai_vs_water/`, `earth_vs_water/`, `fire_vs_water/`, `earth_vs_fire/`, `earth_vs_earth/`, `fire_vs_fire/`, `skai_vs_skai/`, `water_vs_water/` (each `balance.jsonl`, `balance.md`, `fights/`), `log_<cell>.txt`, `log_rej_group*.txt`, `rejected_<cell>.jsonl`, `run_cells.sh`, `rej2.py`, `analyze.py`, `analysis_out.txt`, `mwu.py`, `mwu_out.txt`, `seedcheck/`, `progress.txt`, this README.
