<!-- rts/docs/reports/fire_fm/README.md -->
<!-- Report of package F-M (measurement only) of rts/docs/specs/fire_faction.md: bars FB-1 to FB-11 with measured values, then the Fire AI cells as information. Part of rts/docs/reports/fire_fm. -->
# Fire measurement (F-M)

Branch `review/am-fm`, started from `origin/main` at `d0483fc` (Fire F0 to F4 and F-P merged; Scorching and Burnout on). Release build. No code, tuning data, threshold, bar, weight or profile changed. The only new file is the settings file `rts/data/scripts/fights/fire_faction.json` (see Deviations). The container restarted once during the AI cells; `fire_vs_skai` and the fights were complete, the cells after it were re-run from the worker cache with the same seed and command.

## Bars (as written in the spec)

Margin = the left army's value left minus the enemy's, mean of both seats (range -1 to +1). Analysis: `bars.py` (output `bars_out.txt`) over `sweep/fights.jsonl`, `sweep/hq_floor.jsonl` and `sweep_noscorch/fights.jsonl`; AI bars: `fm.py` (output `fm_out.txt`).

| ID | Bar | Measured | Result |
| --- | --- | --- | --- |
| FB-1 | `fire_ai_mix` at 1500 against `skai_ai_mix`, `water_ai_mix`, `earth_ai_mix`: each mean -0.35 to +0.35 | Skai seats +0.365, +0.306, mean **+0.336**; Water seats -0.077, -0.372, mean **-0.225**; Earth seats -0.225, -0.197, mean **-0.211** | **PASS** (Skai 0.014 under the cap) |
| FB-2 | Slagfist against Shellback at 1500: Fire wins both seats | won both (+0.532, +0.569), mean **+0.550** | **PASS** |
| FB-3 | Skyburner against Roc Rider at 1500: mean +0.10 to +0.40 and Fire wins at least one seat | won both (+0.294, +0.315), mean **+0.304** | **PASS** |
| FB-4 | rule 4 holds for all five Fire combat units at 1500 | cross-faction unit pairs (wins / loses): Ember Slinger 9 / 7, Slagfist 9 / 7, Skyburner 5 / 11, Magma Mortar 8 / 8, Pyroclast 9 / 7 | **PASS** (Pyroclast's first listed win and loss are both about 0.00; its split is 9 / 7 on the sign of the mean margin) |
| FB-5 | no Fire attacker kills a Rooted HQ in under 15 s; the Rooted Caldera fails only against attackers that also fail against the Great Aerie | lowest Fire time 17.4 s (15 Skyburner against the Great Aerie); lowest on the Caldera 18.05 s (Skyburner). Under 15 s on the Rooted Caldera: Stormcaller x10 12.5 s, Thunderhead x7 10.0 s, Ink Lobber x15 6.6 s, Leviathan x7 3.0 s; the same four on the Great Aerie take 10.95, 8.4, 6.55, 3.0 s (all under 15 too) | **PASS** |
| FB-6 | mean of the three FB-1 margins with shipped `fire.json` minus the same with `scorch_units` emptied is at least +0.02 | Skai +0.336 against +0.345 (diff -0.009), Water -0.225 against -0.152 (-0.073), Earth -0.211 against -0.258 (+0.047); mean difference **-0.012** | **FAIL** |
| FB-7 | `fire_vs_skai`: share of Fire combat units trained that can target air, summed, at least 0.35, and at least 0.25 in at least 60 of 72 games | **0.781**; 72 of 72 games at or above 0.25 | **PASS** |
| FB-8 | `fire_vs_skai`: median Fire `worker_losses` at most 16 and median `worker_losses_pre_overrun` at most 4 | median **24.0** and **9.5** (Earth E-M: 32.5 and 6) | **FAIL** (both) |
| FB-9 | Fire wins 12 to 60 of 72 in `fire_vs_skai` and in `fire_vs_water` | Skai cell **5 of 72** (Wilson 3.0 to 15.2); Water cell **71 of 72** (Wilson 92.5 to 99.8) | **FAIL** (both: too low and too high) |
| FB-10 | in each of `fire_vs_skai`, `fire_vs_water`: each of the three openings drawn in at least 10 of 72 games, at least 0.9 distinct play signatures | Skai: standard 29, pressure 24, artillery tech 19; Water: standard 31, pressure 17, artillery tech 24; distinct signatures 72 of 72 in both (1.000) | **PASS** |
| FB-11 | in each of those cells: `burnout` detector use share at least 0.9 of Fire slot-games, median Burnout casts per Fire slot-game at least 3, no game with an `insufficient_health` rejection | use share 1.000 (72 of 72) in both; median casts **60** (Skai cell) and **71** (Water cell); no rejection of any kind named `insufficient_health` in any traced game of any cell | **PASS** |

Result: 8 bars pass (FB-1 to FB-5, FB-7, FB-10, FB-11), 3 fail (FB-6, FB-8, FB-9). Per the spec these gate calling Fire balanced, not the playable build; nothing was tuned.

Sweep check lines (`log_sweep.txt`, not bars): `FIGHTS fights=1800 decided=1786 stalemates=13 unresolved=1 mismatched=266`; `rule1_no_immunity`, `rule4_no_dominant_unit`, `rule4_every_unit_wins` PASS; `rule2_multiplier_band` (drench/structure 0.25), `rule3_counter_margin` (Roc Rider against Leviathan), `rule5_two_answers` (air against Earth), `rule6_hq_floor` (Skai Stormcaller x10 against the Caldera, 12.5 s), `matchups_agree` (no `matchups.json` entry for Earth Bruiser) FAIL. Held-out 1200: played, read by no bar (for the mixes the 750 and 1200 rows are mismatched except where noted in `bars_out.txt`).

## Commands

From the repository root, Release build.

- Sweep: `dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --fights --fight-settings rts/data/scripts/fights/fire_faction.json --out rts/docs/reports/fire_fm/sweep` (211 s, `log_sweep.txt`).
- FB-6 sweep: a scratch copy of `rts/data` with `scorch_units` in `tuning/fire.json` set to `[]` (not committed, not shipped): the same command with `--data <scratch copy>` and `--out rts/docs/reports/fire_fm/sweep_noscorch` (150 s, `log_sweep_noscorch.txt`). The two `fights.jsonl` differ, so the scratch data was read.
- AI cells, `RTS_CHUNK_GAMES=1`, `RTS_WORKER_CACHE=<scratch>`, `--jobs 4`: `--data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 20261211 --jobs 4 --out rts/docs/reports/fire_fm/<cell>` for `fire_vs_skai` (72, 914 s), `fire_vs_water` (72, 2091 s), `earth_vs_fire` (72, 979 s), `fire_vs_fire` (24, 317 s). Logs `log_<cell>.txt`.
- Rejected commands: `python3 ../ai_abilities_am/rej.py rts/docs/reports/fire_fm 20261211 <scratch> fire_vs_skai:72 fire_vs_fire:24 earth_vs_fire:72 fire_vs_water:72` (a `--trace` re-play of every game with the same seed derivation; the winner of all 240 re-played games equals the batch record). Output `rejected_<cell>.jsonl`; split by faction in `rejected_by_faction.txt`.
- Analysis in this folder: `python3 bars.py > bars_out.txt`, `python3 fm.py > fm_out.txt`.

## Seed

Base seed **20261211**. Check: `git fetch -q origin`, then `git grep -l 20261211 $(git for-each-ref --format='%(refname)' refs/remotes/origin)` printed nothing (positive control: spent seed 20261205 matched 113 refs). It is none of 20261128, 20261219, 20261223, 20261026. Each cell ran once. The fight tool uses its own base seed (20261118 in the settings; fights are deterministic).

## Fire AI cells (information; the first two feed FB-7 to FB-11)

Profile `aggressive_s5` both slots, `prototype_1v1`, factions swap on odd games.

| Quantity | fire_vs_skai (72) | fire_vs_water (72) | earth_vs_fire (72) | fire_vs_fire (24, 48 slots) |
| --- | --- | --- | --- | --- |
| Result | Fire 5 of 72 | Fire 71 of 72 | Fire 56 of 72 (66.9 to 85.8) | slot 0 13 of 24 (35.1 to 72.1) |
| Median end tick | 10741.5 | 11225.5 | 11669 | 11241 |
| Burnout casts per Fire slot-game (mean, median, min to max) | 61.0, 60, 23 to 120 | 74.8, 71, 48 to 125 | 78.8, 78, 43 to 120 | 75.4, 74, 45 to 124 |
| Anti-air share of Fire combat units trained | 0.781 | 0.652 | 0.749 | 0.795 |
| Share trained: Ember Slinger / Slagfist / Skyburner / Magma Mortar / Pyroclast | 0.327 / 0.214 / 0.454 / 0.006 / 0 | 0.227 / 0.336 / 0.426 / 0.012 / 0 | 0.292 / 0.242 / 0.457 / 0.009 / 0 | 0.331 / 0.198 / 0.464 / 0.007 / 0 |
| Openings drawn: standard / pressure / artillery tech (Fire slots) | 29 / 24 / 19 | 31 / 17 / 24 | 27 / 22 / 23 | 23 / 11 / 14 |
| Fire wins by opening | 3 of 29, 1 of 24, 1 of 19 | 31 of 31, 17 of 17, 23 of 24 | 24 of 27, 22 of 22, 10 of 23 | n/a |
| Fire workers lost (median; mean) | 24.0; 25.7 | 8.5; 9.2 | 7.0; 9.7 | 17.0; 18.8 |
| Fire workers lost before overrun (median) | 9.5 | 5.0 | 4.0 | 6.0 |
| Fire army supply at 180 / 300 / 450 s (medians) | 10 / 18 / 29 | 14 / 38 / 67.5 | 14 / 38 / 65 | 14 / 31 / 49.5 |
| Distinct play signatures | 72 of 72 | 72 of 72 | 72 of 72 | 24 of 24 |
| Harness `checks_passed` | 1 of 4 | 1 of 4 | 1 of 4 | 1 of 4 |

Anti-air share counts Ember Slinger and Skyburner (the Fire combat units whose weapon `can_target` holds air; Stoker excluded as a worker). The Magma Mortar share is under 1.3 percent and the Pyroclast is never trained.

### Rejected commands by reason (traced re-play, by faction)

| Cell | Fire slot | Other slot |
| --- | --- | --- |
| fire_vs_skai | `field_depleted` 6, `tile_blocked` 1, `tile_occupied` 1 | Skai: `field_depleted` 29, `tile_blocked` 3, `tile_occupied` 1 |
| fire_vs_water | `tile_occupied` 2, `tile_blocked` 1 | Water: `tile_blocked` 3, `tile_occupied` 3 |
| earth_vs_fire | `tile_blocked` 7, `tile_occupied` 1 | Earth: `tile_blocked` 3 |
| fire_vs_fire | `field_depleted` 141, `tile_blocked` 6 (both slots) | |

No Burnout command was rejected in any game (no `insufficient_health`, `on_cooldown` or other Burnout reason appears anywhere).

## Findings (design and measurement, not bar failures)

- **Fire against Skai is one-sided the other way, against Water in Fire's favour.** Fire wins 5 of 72 against Skai and 71 of 72 against Water. FB-7 passes by a wide margin (0.781), so the Skai loss is not a lack of anti-air in the trained mix. Fire's army supply is small against Skai (18 at 300 s, 29 at 450 s, against 38 and 67.5 against Water), and Fire loses a median 24 workers, 9.5 before the overrun (FB-8 asks at most 16 and 4). The loss pattern is Earth's (E-M: 0 of 72, 32.5 workers), a little softer.
- **Scorching is not felt in fights** (FB-6 -0.012): against Water the scorched version is 0.073 worse, against Earth 0.047 better, against Skai about equal. The spec's lever order is `scorch_burn_damage`, then `scorch_enemy_speed_multiplier`, then `scorch_duration_seconds`, then brawler health. Not applied.
- **Burnout is cast 60 to 80 times per Fire slot-game**, against a bar of 3. The bar is met by a wide margin; whether that many casts is the intended behaviour (the unit list, 30 s cooldown and the health cost of 0.25) is a design question. The cast counts are by game; the records carry no health-cost total or by-unit-type split.
- **Fire against Water: all three openings win almost every game** (71 of 72), the one loss is `fire_artillery_tech`. Against Earth the same opening wins 10 of 23, the other two win 46 of 49.
- **`field_depleted` rejections** (gather orders at a depleted field) appear for Fire in the mirror (141 in 24 games) and for Skai against Fire (29 in 72 games). Earlier Earth runs showed the same reason for Earth (A-M report). This is an AI economy finding independent of Fire; I did not look into the cause.
- Earth against Fire: Fire 56 of 72, in line with FB-1's Earth margin of -0.211 in fights.

## Deviations and notes

- **Settings file did not exist.** The spec names `rts/data/scripts/fights/fire_faction.json` and says the builder creates it. Created as a copy of `earth_faction.json` with the five Fire combat units (`fire.ember_slinger`, `fire.slagfist`, `fire.skyburner`, `fire.magma_mortar`, `fire.pyroclast`) added to `units`, `fire_ai_mix` (8 Slagfist, 3 Skyburner, 2 Ember Slinger) added to `compositions`, and flat 750, 1200 (held out) and 1500 kept as in the Earth file. Only the header, `$doc` and the `units` comment text changed otherwise. It lives under `scripts/`, outside the content digest.
- FB-1 uses the mixes through the tool's own scaling at 1500 (the same reading as E-M); at 1500 no row is mismatched.
- FB-4 uses the E-M reading: wins and loses at least one cross-faction unit pair on the mean of both seats, mismatched fights left out, Fire units and mixes excluded as opponents.
- FB-5: "Fire attacker" is read as every Fire row of `hq_floor.jsonl` against all four Rooted HQs (not only the Caldera).

## Not checked

- Share of AI-1 floor activations per game (no counter in the records; the trained mix is given instead).
- Burnout casts by unit type and the health they cost (the records hold only the count).
- Predictor accuracy on Fire pairs: the harness reports one accuracy (0.693, bar 0.85) over all pairs of the run, not Fire pairs alone.
- Flow-field rebuilds per minute in `fire_vs_water` (no counter).
- Any revision round (one is allowed by the spec; none was made here).
- Why Fire loses to Skai (no kite or per-weapon counters; no trace read).

## Files

`sweep/`, `sweep_noscorch/` (`fights.jsonl`, `fights.md`, `hq_floor.jsonl`), `fire_vs_skai/`, `fire_vs_water/`, `earth_vs_fire/`, `fire_vs_fire/` (each `balance.jsonl`, `balance.md`, `fights/`), `log_*.txt`, `rejected_*.jsonl`, `rejected_by_faction.txt`, `bars.py`, `bars_out.txt`, `fm.py`, `fm_out.txt`, this README. Settings file: `rts/data/scripts/fights/fire_faction.json`.
