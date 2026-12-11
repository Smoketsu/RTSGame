<!-- rts/docs/reports/water_strength/README.md -->
<!-- Evidence for proposal P-013 (Is Water too weak?): the developer's hypothesis of 11 Dec 2026 tested on four suspects (units, economy, the flooding mechanic, the AI's Water plan) with the committed re-measure records, a scratch fight sweep with the real game mixes, a read-only flood observer, and paired --balance probes of Water roster variants, split-profile arms (one side's counter-mix off) and mechanic probes on base seed 9317408256421. Measurement only; nothing under rts/src, rts/data or rts/tests changed. Part of rts/docs/reports/water_strength. -->
# Is Water too weak? Evidence for P-013 (11 Dec 2026)

Run on `main` at `8be860f` (no change under `rts/src`, `rts/data` or `rts/tools` since the P-012 re-measure's `dc66932`), Release build (`dotnet build rts/RtsGame.sln -c Release -v q`, 0 errors; `dotnet test` not run), .NET 8, 4 cores. **No code, data, test, bar or threshold changed; nothing was tuned toward a bar.** Every variant is a scratch copy of `rts/data` under the session scratchpad (`p013/data_<variant>`). Machine time about 5 h 15 min (games about 4 h 50 min, the rest the fight sweep and the flood observer).

## Result in one paragraph

Water is not starved and its units are not plainly weaker: its income, workers, producers and spending match every opponent's, and with the real game mixes its army beats Skai's (+0.19) and Fire's (+0.09) in the equal-value fight tool. What beats it in games is different per opponent. **Against Fire and Earth the losses are carried by the opponent's counter-mix**, the AI rule that re-weights its army against what it has seen: with only the opponent's counter-mix switched off (Water unchanged), Water wins 21 of 24 against Fire and 24 of 24 against Earth (control 2 and 6). Those counter-mixes buy ranged armies (Skyburner, Ember Slinger; Lancer), and Water fights 85 to 99 percent of its damage off its own flood, where its units are slowed and have no long-range answer it actually builds. **Changing Water's own roster moves little**: six roster variants of the Water plan change Water's wins by -2 to +2 of 24 in every cell; taking only Water off the counter-mix (fixed plan weights) gives +4 against Fire and +5 against Earth (not significant at 24 games each). **Against Skai nothing measured moves Water**: 0 to 2 of 24 in every variant and every AI setting, including both counter-mixes off.

## Commands

From the repository root; build once, then `--no-build`. `<S>` is `/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/p013`.

- **Variant data copies**: `python3 rts/docs/reports/water_strength/make_variants.py /home/user/RTSGame <S> [variant ...]` (table in section 4; `diff -r rts/data <S>/data_<v>` shows only the intended lines; `data_ctl` is byte-identical to `rts/data`).
- **Balance cells**: `bash rts/docs/reports/water_strength/run_games.sh <S> <variant> <cell>:24 ...`, which runs `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<S>/cache/<v> dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data <S>/data_<v> --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games 24 --seed 9317408256421 --jobs 4 --out <S>/games/<v>/<cell>_24`: the re-measure's invocation with only `--data` changed. Base seed **9317408256421** (the P-012 re-measure seed), so game g of a cell has the same derived seed and seat order in every variant; every comparison is paired game by game. No other seed was used.
- **Control check**: the shipped copy's 24 `fire_vs_water` games equal games 0 to 23 of the P-012 re-measure's shipped run in result, end tick and state hash (24 of 24; `analyze_variants.py --ref`).
- **Split-profile arms** (`wcm`, `ocm`): `--balance` gives both seats one profile, and the counter-mix switch `use_counter_mix` is profile-wide, so a scratch runner (`splitplay_Program.cs.txt`, project `floodobs.csproj.txt` renamed) calls the harness's own public `GameRunner.Play` with a different `AiProfile` object per seat, the same seed derivation and the same summary observer; `run_split.sh <S>` runs it. With both profiles from the shipped copy it reproduced the `--balance` record of `fire_vs_water` game 0 byte for byte. No code changed.
- **Flood observer**: `floodobs_Program.cs.txt` replays a game exactly as `GameRunner.Play` (its result and end tick equalled the batch record in 36 of 36 games) and, read-only, classifies every hit dealt or taken by a mobile armed Water unit by whether that unit stood on its own team's flood: `dotnet <build>/floodobs.dll <S>/data_ctl 9317408256421 <cell> 0 12 aggressive_s5`, games 0 to 11 of each cell; raw lines `obs_ctl.jsonl`, table `python3 obs.py obs_ctl.jsonl <cell>=<balance.jsonl> ... > obs_out.txt`.
- **Fight sweep**: `dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --fights --fight-settings rts/docs/reports/water_strength/fights_p013.json --out <S>/fights` (840 fights, 202 s), then `python3 mixfights.py <S>/fights/fights.jsonl > mixfights_out.txt`.
- **Records** (suspect b): `python3 records.py rts/docs/reports/remeasure_p009_p011 > records_out.txt` (committed re-measure, base seed 7701042219).
- **Variant tables**: `python3 analyze_variants.py <S> --ref fire_vs_water <S>/../p012_remeasure/on/fire_vs_water/balance.jsonl > variants_out.txt`; the 72-game extension in a separate folder holding only the two 72-game runs (`variants72_out.txt`).
- Statistics: Wilson 95 percent intervals; exact two-sided sign test over games whose winner differs. **Every probe here was chosen and measured on the same games; a variant picked as the best of several on these games will look better than it is on fresh games.**

## 1. Suspect (b), economy and tempo: ruled out

Committed re-measure records (seed 7701042219, 72 games per cross cell), medians per slot-game (`records_out.txt`):

| Side | Income per 60 s at 180 / 300 / 450 s | Workers 180 / 300 / 450 s | Producers 180 / 300 / 450 s | Non-worker spend by 180 / 300 / 450 s | First army unit, s | Army supply 180 / 300 / 450 s |
| --- | --- | --- | --- | --- | --- | --- |
| Water vs Skai | 1353 / 1715 / 1658 | 17 / 23 / 20 | 4 / 6 / 8 | 1650 / 5100 / 9505 | 90 | 12 / 21.5 / 14 |
| Skai vs Water | 1365 / 1925 / 2165 | 17 / 25 / 28 | 4 / 7 / 12 | 1825 / 4850 / 10208 | 69 | 12 / 32 / 60 |
| Water vs Fire | 1330 / 1740 / 1940 | 16 / 25 / 25 | 3 / 7 / 10 | 1650 / 5070 / 10200 | 90 | 11 / 28 / 29 |
| Fire vs Water | 1370 / 1920 / 2145 | 17 / 26 / 28 | 2 / 5 / 8 | 1675 / 4750 / 10125 | 87 | 12 / 33 / 64 |
| Water vs Earth | 1255 / 1740 / 2025 | 16 / 24 / 27 | 4 / 7 / 11 | 1700 / 4675 / 10265 | 90 | 14 / 32 / 43 |
| Earth vs Water | 1335 / 1785 / 1933 | 17 / 25 / 26 | 2 / 5 / 7 | 1550 / 4825 / 10190 | 68 | 12 / 30 / 52 |

- Up to 300 s Water earns, staffs and spends like its opponents (it spends the most of any faction by 300 s, 4675 to 5100) and has as many or more producers. Its army value per supply trained (61 to 65) is in the same range as Earth and Fire (58 to 61) and below Skai (67).
- Water's first army unit is about 20 s later than Skai's and Earth's (90 s against 68 to 69 s); Fire's is at 87 s. Small.
- The games turn **between 300 and 450 s**: the opponent's army doubles (Skai 32 to 60, Fire 33 to 64, Earth 30 to 52) while Water's stalls or falls (14, 29, 43) and Water is overrun (median 338 s against Skai, 393 s against Fire, 400 s against Earth). Water's later income gap is a result of losing fights, not a cause: its income at 300 s equals the mirror's (1773).

## 2. Suspect (a), the units: the fight tool says Water's real mix holds

`fights_p013.json`: the real game mixes (from the trained counts) at 1500, flat, kiting on for every ranged unit the AI's rule D.6.2 can move (Skai's Windrunner and Talon added to P-012's list). Water's margin (its value left minus the opponent's), mean of both seats (`mixfights_out.txt`):

| Water side | vs Skai's game mix (Windrunner 10, Roc 3, Talon 2) | vs Fire's (Ember 4, Skyburner 5, Slagfist 3) | vs Earth's (Bruiser 5, Lancer 6, Sentinel 1) |
| --- | --- | --- | --- |
| Water's mix against Skai (Reef 7, Spout 3, Grasper 3, Shell 1) | **+0.19** | +0.09 | -0.49 |
| Water's mix against Fire (Reef 6, Spout 4, Grasper 3, Shell 1) | +0.41 | **+0.19** | -0.50 |
| Water's mix against Earth (Reef 5, Spout 4, Grasper 4, Shell 1) | +0.40 | +0.35 | **-0.41** |
| Spoutling-heavy (Spout 5, Grasper 2, Shell 1, Reef 1) | -0.48 | -0.55 | -0.63 |
| Grasper-heavy (Grasper 6, Shell 1, Spout 1, Reef 1) | +0.35 | +0.63 | +0.44 |
| Shellback-heavy (Shell 4, Grasper 2, Spout 1, Reef 1) | -0.08 | -0.39 | -0.63 |
| Anti-air (Spout 4, Leviathan 1, Shell 2, Grasper 1) | +0.82 | +0.69 | +0.10 |
| single Leviathan / Shellback / Grasper / Reef Runner / Spoutling / Brinecaster | +0.98 / +0.43 / -0.54 / -0.39 / -0.05 / -0.39 | +0.89 / +0.73 / +0.08 / +0.28 / -0.06 / -0.01 | +0.79 / +0.46 / -0.50 / -0.37 / -0.34 / -0.07 |

- In a stand-up fight at equal value, Water's real armies beat Skai's and Fire's real armies and lose to Earth's. The fight tool casts no Burnout (P-012) and fights one wave on open ground.
- The **flooded** case of the same sweep is not used: the fight tool gives the flood to seat 1, and seat 1 wins whichever factions fight (Earth's mix against Skai's, Fire's against Earth's and the reverse all go to seat 1), so it measures the seat, as P-012 found.
- Unit facts that the fight tool shares with the games: Water's units are the only water-layer units, so they move at 0.85 of their speed on dry ground (`terrain.json`, "Water faction (weak on dry land)", placeholder); the Reef Runner and Shellback hit flyers only while standing on water; Water's main units are short-ranged (Pummeler 1, Shellback 2, Reef Runner 4, Spoutling 5) while the units the opponents' counter-mix buys reach 5 to 7 (Ember Slinger 5, Talon 6, Skyburner 7, Lancer 7). Water's long-range units, the Brinecaster (7) and Leviathan (9), need research and rare and are trained 0 to 4 times per game.

## 3. Suspect (c), the flooding mechanic: Water fights off its flood

Flood observer, shipped data, games 0 to 11 of each cell (`obs_out.txt`; damage summed over the games):

| Cell | Water wins | Damage dealt by Water's army while on its own flood, share (before 450 s) | Damage taken by Water's army on its own flood, share (before 450 s) | Damage Water dealt to flyers on / off its flood | Water army time on its own flood, median share (before 450 s) |
| --- | --- | --- | --- | --- | --- |
| skai_vs_water | 1 of 12 | 0.340 (0.258) | 0.229 (0.174) | 11179 / 8184 | 0.563 (0.531) |
| fire_vs_water | 1 of 12 | 0.147 (0.056) | 0.091 (0.030) | 0 / 0 | 0.445 (0.484) |
| earth_vs_water | 3 of 12 | 0.030 (0.014) | 0.059 (0.009) | 0 / 0 | 0.318 (0.372) |

- Water's army stands on its own flood a third to a half of the time, but that is idle time at home: before 450 s, when the games are decided, **only 1 to 6 percent of Water's damage against Earth and Fire, and 26 percent against Skai, is dealt from its own water**. The flood's bonuses (speed x1.15 to x1.3, healing 2 per second, enemy slow, Reef Runner and Shellback anti-air) mostly do not reach the fights. `prototype_1v1` has no water of its own; all water is Water's flood near its Tidepools.
- Against Skai, 58 percent of Water's damage to flyers is dealt on the flood (Reef Runners and Shellbacks shooting air only there).
- The wave is never cast: the AI trains no Tidecaller in any committed Water cell (`wave` 0 in every record).
- Probe `floodoff` (every flood source output 0: Tidepool, Grand Shell, Tidecaller): PENDING_FLOODOFF.

## 4. Suspect (d), the AI's Water plan: roster variants (main probe)

### 4.1 Variants

Each edits only the Water plan of the scratch `ai/aggressive_s5.json` (the plan composition and the composition of all four Water openings, so every opening plays the variant's mix; build orders unchanged unless listed), so the opponent plays the shipped profile, except where marked.

| Variant | Water plan weights | Other edits | Why |
| --- | --- | --- | --- |
| `ctl` | shipped: Pummeler 30, Shellback 10, Brinecaster 10, Spoutling 10, Reef Runner 30 (openings differ, see the profile) | none | control |
| `spout` | Spoutling 50, Pummeler 20, Shellback 10, Brinecaster 10, Reef 10 | none | Spoutling-heavy (anti-air and drench) |
| `best` | Pummeler 40, Shellback 30, Leviathan 20, Spoutling 10 | Reef Workshop at 16 supply in every Water build order (Leviathan reachable) | the fight tool's strongest units and mix |
| `aa` | Spoutling 40, Leviathan 20, Shellback 20, Pummeler 10, Reef 10 | `min_anti_air_share` 0.4 (rule AI-1, Water plan only); Reef Workshop as `best` | anti-air-leaning |
| `even` | Pummeler, Shellback, Brinecaster, Spoutling, Reef Runner, Leviathan 15 each | `support_units` Tidecaller 1 per 12 army supply; Reef Workshop as `best` | even mix, the only variant with the Tidecaller |
| `noreef` | Pummeler 30, Shellback 10, Brinecaster 10, Spoutling 10 | Tidepool no longer trains the Reef Runner; the plan's `scout_unit` removed | the Reef-Runner-heavy mix P-012 pointed at |
| `wcm` | shipped | **Water's** profile only: `use_counter_mix`, `use_tech_on_demand`, `use_rare_priority`, `use_predictor_mix` false, `predictor_kite_factor` 1 (split runner) | Water plays its plan weights, opponent shipped |
| `ocm` | shipped | the **opponent's** profile only, the same switches (split runner) | which side's counter-mix matters |
| `cmoff` | shipped | the same switches in the one profile, **both seats** | counter-mix off for everyone |
| `cmbest` | as `best` | as `cmoff` (both seats) | fixed best roster |

Dropped for machine time: a Grasper-heavy and a Shellback-heavy plan (their units lead `best`), and the Earth cell of `dry100`. Every Water unit appears in at least one variant (Tidecaller in `even`, Brinecaster in `spout`, `even`, `noreef`, Leviathan in `best`, `aa`, `even`).

### 4.2 Results, 24 paired games per cell (Water wins)

`variants_out.txt` (full rows with end ticks and both trained mixes). Flips are games won by Water only in the variant / only in the control.

PENDING_VARIANT_TABLE

### 4.3 What the AI actually trains

PENDING_TRAINED

## 5. Extension to 72 games

PENDING_EXT

## 6. Reading

PENDING_READING

## Not checked

- Fresh seeds: every game here is on base seed 9317408256421, the P-012 re-measure's, and the variants were chosen and compared on the same games.
- The Grasper-heavy and Shellback-heavy plans in games (fight tool only), `dry100` against Earth and Skai, `floodoff` against Fire and Earth, `even` against Fire and Earth.
- A per-plan counter-mix switch as real code: `wcm` is measured with a scratch runner that gives Water its own profile object; the AI has no such key today.
- Why the opponent's ranged counter-mix wins in games while the fight tool at 1500 gives Water the edge against Fire's real mix: Burnout (P-012), army size (games reach 50 to 65 supply), reinforcement in waves and where the fights happen are candidates; no probe isolates them.
- Skai's win against Water: no Water-side change measured here moves it; the P-009 levers (Momentum, kiting) were not re-run.
- Maps other than `prototype_1v1`; the flood observer on variants (shipped data only, 12 games per cell); `dotnet test`, the fight sweep's design-rule checks, the response suite.

## Files

`make_variants.py`, `run_games.sh`, `run_split.sh`, `splitplay_Program.cs.txt`, `floodobs_Program.cs.txt`, `floodobs.csproj.txt`, `records.py`, `records_out.txt`, `fights_p013.json`, `mixfights.py`, `mixfights_out.txt`, `obs.py`, `obs_ctl.jsonl`, `obs_out.txt`, `analyze_variants.py`, `variants_out.txt`, `variants72_out.txt`, this README. Batch records, logs and data copies stay in the scratchpad.
