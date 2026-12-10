<!-- rts/docs/reports/fire_vs_water/README.md: evidence for proposal P-012 (Fire against Water, FB-9 fails high): record analysis of the committed fire_fm and remeasure_p009_p011 cells, scratch fight sweeps with the AI's real mixes, and paired --balance probes on base seed 7701042219 (control, Scorching off, Burnout halved, Burnout off, plus the Burnout-halved collateral cells). Measurement only; no code, data, test, bar or threshold changed. Part of rts/docs/reports/fire_vs_water. -->
# Fire against Water: why Fire wins (evidence for P-012)

Run 10 Dec 2026 on `main` at `00267c3`, Release build (`dotnet build rts/RtsGame.sln -c Release -v q` once, then `--no-build`), .NET 8, 4 cores shared with another agent's harness jobs. Machine time about 2 h 20 min (batches about 2 h 10 min, fight sweeps and two traces the rest). Every data change was made in scratch copies of `rts/data` outside the repository and deleted afterwards; nothing under `rts/src`, `rts/data` or `rts/tests` changed.

## Commands

- **Balance probes** (`run.sh`, `run2.sh`; the scratch paths in them are this session's): `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<scratch> dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data <scratch copy> --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 7701042219 --jobs 4 --out <scratch>`: the form of `remeasure_p009_p011/run_cells.sh`, same base seed, so game g is the re-measure's game g. No new seed was used.
- **Control check.** The unchanged copy reproduced the first 24 `fire_vs_water` records of `remeasure_p009_p011` exactly: 24 of 24 equal in result, end tick and state hash; content digest `194e5eb8e8564b47` in both (`compare.py`).
- **Fight sweeps**: `dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data <copy> --fights --fight-settings <fights_mix_off.json | fights_mix_kite.json> --out <scratch>` (544 fights each, 168 to 273 s). The settings are `scripts/fights/fire_faction_kite.json` cut to the eleven `fights.json` units (needed by `matchups.json`) plus six mixes, flat and flooded at 1500; the kite file lists every ranged Fire, Water and Earth unit in `kite_units` (the AI's rule D.6.2 for both seats). Header comments were added to the committed copies after the run.
- **Analysis**: `cells.py` (per-faction medians across cells, output `cells_out.txt`), `trade.py` (whole-game value lost from the traced `lost=` fields, `trade_out.txt`), `mixfights.py` (`fights_out.txt`), `compare.py` and `compare2.py` (paired probe tables, `probes_out.txt`). Two traced games (`--trace --game 2` and `3`, same seed) were read by eye for the timeline.

## 1. What the committed records say

`cells.py`, medians per slot-game, re-measure (seed 7701042219) unless marked:

| Side, cell | Wins | Army supply 180 / 300 / 450 s | Income per 60 s at 180 / 300 / 450 s | Workers lost (pre-overrun) | Trained per game |
| --- | --- | --- | --- | --- | --- |
| Water against Fire | 5 of 72 | 11 / 28 / 29 | 1330 / 1740 / 1940 | 20 (3.5) | Reef Runner 42.1, Spoutling 27.4, Grasper 20.8, Shellback 6.0, Leviathan 1.2, Ink Lobber 1.1 |
| Water against Earth | 24 of 72 | 14 / 32 / 43 | 1255 / 1740 / 2025 | 16 (2) | Reef 38.6, Spout 32.7, Grasper 27.8, Shell 7.3 |
| Water against Skai | 4 of 72 | 12 / 21.5 / 14 | 1352 / 1715 / 1658 | 31 (4) | Reef 43.5, Spout 18.2, Grasper 17.5, Shell 6.3, Lev 2.4 |
| Fire against Water | 67 of 72 | 12 / 33 / 64 | 1370 / 1920 / 2145 | 9.5 (6) | Skyburner 39.9, Ember Slinger 34.6, Slagfist 24.1, Mortar 1.0 |
| Fire against Earth | 35 of 72 | 14 / 36 / 56 | 1275 / 1785 / 1980 | 12.5 (5) | Sky 52.0, Ember 25.7, Slag 21.8 |
| Fire against Skai | 9 of 72 | 12 / 22 / 32 | 1350 / 1713 / 1680 | 27 (9) | Sky 37.6, Ember 27.6, Slag 17.0 |
| Water against Fire, F-M (seed 20261211) | 1 of 72 | 13 / 28 / 32 | 1280 / 1735 / 1950 | 26 (4.5) | Grasper 32.8, Reef 24.7, Spout 20.3, Shell 11.0 |

Readings: Water's income is the same against all three opponents (1715 to 1740 at 300 s), so Water is not starved; Fire earns about 8 percent more against Water (1920) than against Earth (1785) and loses the fewest workers there. The game turns between 300 and 450 s: Fire's army grows 33 to 64 while Water's stays at 28 to 29 (against Earth Water reaches 43). Burnout casts per Fire slot-game are not higher against Water (73.0) than against Earth (78.9) (`remeasure_p009_p011/README.md`). Whole-game army value lost, Water over its opponent (`trade_out.txt`): 1.48 against Fire, 1.40 against Earth.

**`field_depleted`**: Water's 1510 rejections in the re-measure come from 3 of 72 games (13: 780, 16: 266, 57: 464; Fire also has 262 in game 57). They are the three longest games of the cell (end ticks 20358, 19392, 21483; median 11005.5): every field near the remaining bases is mined out and the gather orders bounce. Water won two of the three. `skai_vs_water` shows the same (its five games with the reason end at 15769 to 24998). F-M had no game longer than 15606, hence 0. Scorching never boils or scorches a tile with a resource field (`ScorchingMechanic.cs` line 273), and Tenders are ground units unaffected by water. Not starvation, not boiling.

**The map**: `prototype_1v1` has no water of its own (no water rows; heights 0, 1, 2, 4). All water is Water's own flood from Tidepools and the Grand Shell (1 depth unit per second each, capacity 40, `tidepool.json`). Boiling removes water from struck tiles; the flood refills from the sources on the next updates (`FloodingMechanic.Update` reads the grid each second).

## 2. Plain fights with the AI's real mixes (scratch sweeps, 1500, flat)

`water_game_vf` = Reef 6, Spout 4, Grasper 3, Shell 1 (Water's trained mix against Fire); `fire_game_vw` = Ember 4, Sky 5, Slag 3; `water_game_ve` and `earth_game_vw` = the same for the Earth cell (Reef 5, Spout 4, Grasper 4, Shell 1; Bruiser 5, Lancer 6, Sentinel 1). Margin = first side's value left minus the other's, mean of both seats (`fights_out.txt`).

| Pair | Kite off, shipped | Kite on, shipped | Kite on, Scorching off |
| --- | --- | --- | --- |
| `fire_ai_mix` against `water_ai_mix` (FB-1) | -0.122 | -0.131 | -0.240 |
| `fire_game_vw` against `water_game_vf` | **-0.165** | **-0.186** | -0.127 |
| `fire_game_vw` against `water_ai_mix` | -0.587 | -0.533 | -0.576 |
| `earth_game_vw` against `water_game_ve` | **+0.425** | +0.409 | +0.409 |

The kite-off FB-1 pair reproduces P-010's burn-2 value (-0.122). With the mixes the AIs really train, Water still wins the stand-up fight against Fire (-0.165, -0.186 with kiting), while Earth crushes Water's mix (+0.425) yet wins only 48 of 72. Plain fights do not order these cells; the fight tool never casts Burnout. The flooded case is decided by which seat owns the water (seat swings of 1.4 to 1.8) and is not used.

## 3. Paired probes, `fire_vs_water`, games 0 to 23 (control 22 Fire wins)

One change each in a scratch copy of `tuning/fire.json`. Flips are against the same game of the control; sign test two-sided. `compare.py`, `compare2.py`, `probes_out.txt`.

| Variant | Fire wins | Flips to Water / to Fire (p) | Water army 300 / 450 s | Fire army 300 / 450 s | Burnout casts (median) | Median end tick |
| --- | --- | --- | --- | --- | --- | --- |
| control (shipped) | 22 of 24 | n/a | 28.5 / 29.5 | 34 / 62 | 66 | 10980.5 |
| Scorching off: `scorch_boils_water` false, slow 1, burn 0 | 23 | 1 / 2 (1.00) | 27 / 27 | 32 / 60 | 78.5 | 11484 |
| Burnout halved: speed 1.15, damage 1.25 | 17 | 5 / 0 (0.0625) | 29.5 / 38 | 30 / 55 | 83.5 | 12474 |
| Burnout off: `burnout_units` [] | 18 | 5 / 1 (0.219) | 28.5 / 34 | 32 / 59 | 0 | 11170 |

Scorching off is the upper bound of every Scorching variant (boiling off, slow and burn off for water-layer units, burn back to 1), so those were not run separately: none can move the cell. Burnout off and halved each turn about 5 of 22 Fire wins, and neither brings Fire below 17 of 24.

### Burnout halved in Fire's other cells (72 games each)

Compared with the re-measure records of the same games (no separate control was run for these two cells; the build, content digest and seed are the ones the `fire_vs_water` control reproduced exactly).

| Cell | Re-measure, same games | Burnout halved | Flips to Fire / against Fire (p) | Fire army 300 / 450 s (was) | Other side's army 300 / 450 s (was) |
| --- | --- | --- | --- | --- | --- |
| `fire_vs_skai` | Fire 9 | **3** | 1 / 7 (0.0703) | 19 / 22 (22 / 32) | 30 / 58 (29 / 52) |
| `earth_vs_fire` | Fire 35 | **24** | 10 / 21 (0.0708) | 38 / 52 (36 / 56) | 30 / 53 (29 / 44) |

A general Burnout cut costs Fire about 6 wins against Skai (already below FB-9's 12) and 11 against Earth. The 72-game `fire_vs_water` run of Burnout halved was started and stopped after 6 games to stay inside the machine-time budget; the variant is rejected on the two cells above whatever its Water figure.

## Not checked

- Drench dousing Burnout (P-012 option A) and a Water AI rule against burning units (option C): both need code; not measured.
- Burnout damage alone (the spec's first lever), the health cost, a longer cooldown and burn 1: not run (machine time); Scorching off bounds burn 1.
- Burnout halved on all 72 `fire_vs_water` games (stopped after 6 for machine time); the Water figure is 24 games.
- Why Fire still wins 18 of 24 with Burnout off: Fire's income lead at 300 s and Water's Reef-Runner-heavy mix are the visible differences; no probe isolates them.
- Traces were read for two games only; no per-30 s loss timeline for the probes.
- Any map but `prototype_1v1`; seat effects; the fight tool's flooded case (seat-dominated).
- Probe results were chosen and measured on the same 24 games; they are optimistic as forecasts for fresh games.

## Files

`cells.py`, `cells_out.txt`, `trade.py`, `trade_out.txt`, `mixfights.py`, `fights_out.txt`, `fights_mix_off.json`, `fights_mix_kite.json`, `compare.py`, `compare2.py`, `probes_out.txt`, `run.sh`, `run2.sh`, this README. Batch records and traces stayed in scratch and are not committed.
