<!-- rts/docs/reports/water_strength/README.md -->
<!-- Evidence for proposal P-013 (Is Water too weak?): the developer's hypothesis of 11 Dec 2026 tested on four suspects (units, economy, the flooding mechanic, the AI's Water plan) with the committed re-measure records, a scratch fight sweep with the real game mixes, a read-only flood observer, and paired --balance probes of Water roster variants, split-profile arms (one side's counter-mix off) and mechanic probes on base seed 9317408256421. Measurement only; nothing under rts/src, rts/data or rts/tests changed. Part of rts/docs/reports/water_strength. -->
# Is Water too weak? Evidence for P-013 (11 Dec 2026)

Run on `main` at `8be860f` (no change under `rts/src`, `rts/data` or `rts/tools` since the P-012 re-measure's `dc66932`), Release build (`dotnet build rts/RtsGame.sln -c Release -v q`, 0 errors; `dotnet test` not run), .NET 8, 4 cores. **No code, data, test, bar or threshold changed; nothing was tuned toward a bar.** Every variant is a scratch copy of `rts/data` under the session scratchpad (`p013/data_<variant>`). Machine time about 5 h 40 min (16:36 to 22:14 on 4 cores; the 5-hour budget was exceeded to run the Earth and Skai cells of the dry-speed probe after its Fire cell moved).

## Result in one paragraph

Water is not starved and its units are not plainly weaker: its income, workers, producers and spending match every opponent's, and with the real game mixes its army beats Skai's (+0.19) and Fire's (+0.09) in the equal-value fight tool. What beats it in games differs per opponent. **Against Fire and Earth the losses are carried by the opponent's counter-mix**, the AI rule that re-weights its army against what it has seen: with only the opponent's counter-mix switched off (Water unchanged), Water wins 21 of 24 against Fire and 24 of 24 against Earth (control 2 and 6). Those counter-mixes buy ranged armies (Skyburner, Ember Slinger; Lancer), and before 450 s Water deals 94 to 99 percent of its damage off its own flood, where its units are slowed and short-ranged; with Water units unslowed on dry ground Water wins 11 of 24 against Fire (p 0.012). **Changing Water's own roster moves little**: of six Water-side AI variants only the anti-air plan matters, and only against Fire (8 of 24; 21 of 72 on extension against 6, p 0.0026). **Against Skai nothing measured moves Water**: 0 to 3 of 24 in every variant, every AI setting and both mechanic probes.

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
- Probe `floodoff` (every flood source output 0: Tidepool, Grand Shell, Tidecaller), `skai_vs_water` only: Water **0 of 24** (control 2; 0 flips to Water, 2 away, p 0.5); Water army 23.5 / 12 at 300 / 450 s (control 22 / 14). At this floor it cannot show how much the flood is worth; it shows that removing it does not cost Water a measurable amount against Skai. The `--balance` run's closing fight sweep refused the data (its settings name the Tidepool as the flood source, which now has output 0), so the 24 records were taken from the run's worker cache, the same lines `--balance` writes; its determinism spot check did not run.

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

Dropped for machine time: a Grasper-heavy and a Shellback-heavy plan (their units lead `best`; both in the fight sweep), and `even` against Fire and Earth. Every Water unit appears in at least one plan (Tidecaller in `even`, Brinecaster in `spout`, `even`, `noreef`, Leviathan in `best`, `aa`, `even`), but the **Tidecaller was never trained**: it is reachable only through rule SU, which is off for every faction in `aggressive_s5` (`use_support_units` false). `dry100` (`water_unit_dry_speed_multiplier` 0.85 to 1.0 in `tuning/terrain.json`) and `floodoff` are the probes of suspects (a) and (c).

### 4.2 Results, 24 paired games per cell (Water wins)

`variants_out.txt` (full rows with end ticks and both trained mixes). Flips are games won by Water only in the variant / only in the control.

| Variant | `skai_vs_water` | `fire_vs_water` | `earth_vs_water` | Water army at 450 s (Skai / Fire / Earth cell) |
| --- | --- | --- | --- | --- |
| `ctl` | 2 (2.3 to 25.8) | 2 (2.3 to 25.8) | 6 (12.0 to 44.9) | 14 / 29.5 / 40.5 |
| `spout` | 1; 0 / 1 (1.0) | 3; 3 / 2 (1.0) | 8; 5 / 3 (0.73) | 14.5 / 30.5 / 45 |
| `best` | 0; 0 / 2 (0.5) | 2; 2 / 2 (1.0) | 6; 5 / 5 (1.0) | 17 / 34.5 / 41.5 |
| `aa` | 3; 3 / 2 (1.0) | **8; 7 / 1 (0.070)** | 9; 7 / 4 (0.55) | 26 / 39.5 / 38 |
| `even` | 0; 0 / 2 (0.5) | not run | not run | 12 / - / - |
| `noreef` | 0; 0 / 2 (0.5) | 1; 1 / 2 (1.0) | 5; 4 / 5 (1.0) | 16.5 / 38 / 43 |
| `wcm` (Water's counter-mix off) | 1; 0 / 1 (1.0) | 6; 5 / 1 (0.22) | 11; 7 / 2 (0.18) | 17 / 35.5 / 45.5 |
| `ocm` (opponent's counter-mix off) | not run | **21; 19 / 0 (0.000004)** | **24; 18 / 0 (0.000008)** | - / 50.5 / 62.5 |
| `cmoff` (both off) | 0; 0 / 2 (0.5) | **19; 17 / 0 (0.00002)** | **24; 18 / 0 (0.000008)** | 27 / 52 / 61.5 |
| `cmbest` (both off, best roster) against `cmoff` | 0; 0 / 0 | 5; 1 / 15 (0.0005) | 24; 0 / 0 | 24.5 / 44 / 62 |
| `floodoff` (mechanic probe) | 0; 0 / 2 (0.5) | not run | not run | 12 / - / - |
| `dry100` (Water units not slowed on dry ground) | 2; 2 / 2 (1.0) | **11; 10 / 1 (0.012)** | 10; 7 / 3 (0.34) | 19.5 / 36.5 / 40.5 |

Each cell: Water wins of 24 (Wilson 95 percent interval for the control), then flips to Water / away from Water against the control and the sign-test p. Opponent army at 450 s, end ticks and both trained mixes are in `variants_out.txt`. **Picking the best of these on the same games is optimistic.**

- **No Water plan roster lifts Water into 12 to 60 of 72 against Skai** (0 to 3 of 24 everywhere).
- **Against Fire only `aa` moves Water by more than noise** among the roster plans (8 of 24, p 0.07; 21 of 72 on extension, section 5). `wcm` (+4) and the others (-1 to +1) do not.
- **Against Earth Water is already inside 12 to 60 of 72 in the re-measure (24 of 72)**; on this seed the control is 6 of 24, and no roster plan moves it significantly (+3 to +5 at best, p 0.18 to 0.55).
- The opponent's counter-mix carries the Fire and Earth results (`ocm`, `cmoff`). The fixed best-of-fight-tool roster is **worse** than the shipped weights once nobody counters (`cmbest` against `cmoff`: 1 flip to Water, 15 away against Fire).

### 4.3 What the AI actually trains

- **The plan's weights barely reach the army.** With the counter-mix on, the plan composition is only the base share: once the AI has seen 8 enemy supply, 70 percent of the mix comes from the counter-mix's predictor (`counter_weight` 0.7, `AiCounter.Integers`). `spout` (Spoutling 50, Reef Runner 10) still trains Reef Runners 35 and Spoutlings 21 per game against Skai (control 43 and 18); `best` (no Reef Runner at all) still trains 24 to 32 Reef Runners; Leviathans stay at 1 to 3 per game in every variant that weights them (the unlock comes late, `reports/water_ai_diagnosis`). Removing the Reef Runner from the Tidepool (`noreef`) moves its share to Pummelers (41 to 42 per game) and changes nothing in the results.
- **The anti-air floor does reach the army**: `aa` trains 27 Spoutlings per game against Skai (control 18), 36 against Fire (26) and 44.5 against Earth (36); rule AI-1 is applied after the counter-mix.
- **The opponent's counter-mix answers Water with range.** Fire trains Skyburner 37 and Ember Slinger 36 per game with its counter-mix, Slagfist 49 without it; Earth trains Lancer 44 and Bruiser 38 with it, Bruiser 62 to 69 without. Skai trains 80 to 90 Windrunners whatever either side does (56 to 65 when its own counter-mix is off).

## 5. Extension to 72 games

Two variants were extended to all 72 games of `fire_vs_water` (games 24 to 71 played with the split runner, which equals `--balance` record for record: checked on game 0 of `ctl` and of `aa`). The control's 72 games are the P-012 re-measure's shipped run (its games 0 to 23 equal this report's control exactly). `variants72_out.txt`:

| Variant | Water wins of 72 (Wilson 95 %) | Flips to / away from Water (sign p) | Games 24 to 71 only (not used to pick the variant): variant / control, flips | Water army 300 / 450 s | Fire army 300 / 450 s |
| --- | --- | --- | --- | --- | --- |
| `ctl` | 6 (3.9 to 17.0) | - | 4 of 48 | 28 / 29 | 34 / 65 |
| `aa` | **21** (19.9 to 40.5) | 19 / 4 (**0.0026**) | **13** / 4 of 48, 12 / 3 (0.035) | 29 / 35.5 | 32 / 58 |
| `wcm` | 11 (8.8 to 25.3) | 10 / 5 (0.30) | 5 / 4 of 48, 5 / 4 (1.0) | 27 / 33 | 34 / 64 |

`aa` was picked as the best of eight Water-side variants on games 0 to 23; on the 48 games it was not picked on it still wins 13 against 4, so the effect is not only selection, but these are still games of one seed. `wcm`'s 24-game gain (+4) does not hold on the other 48 games. Neither was extended against Earth or Skai.

## 6. Reading

- **Economy (b): not the cause** (high confidence). Same income, workers, producers and spending to 300 s; the gap opens after Water loses its army.
- **The AI's Water roster (d): worth a few games, not the gap** (high confidence). Five roster plans and the Water-only counter-mix switch move Water by -2 to +5 of 24 per cell, none significant; the plan weights barely reach the army because the counter-mix sets 70 percent of it. The one roster that matters is the anti-air floor (`aa`), and only against Fire: 21 of 72 against 6, and 13 against 4 on the 48 games it was not chosen on. Its likely mechanism is more Spoutlings, hence more drench hits that end Burnout (P-012 option A); `burnout_doused` was not tabulated here.
- **The units under game conditions (a), with the flood mechanic (c): the main cause against Fire and Earth** (medium confidence). Fire's and Earth's counter-mixes answer Water with range (Skyburner, Ember Slinger, Lancer); with only the opponent's counter-mix off Water wins 21 and 24 of 24. Water fights 94 to 99 percent of its damage off its flood before 450 s, at 0.85 speed, with short-ranged units; letting Water units move at full speed on dry ground (`dry100`) gives +9 of 24 against Fire (p 0.012) and +4 against Earth. A human opponent can build the same ranged army, so this is the faction against massed range on dry ground, not only the AI. The fight tool at 1500 still gives Water the edge against Fire's real mix, so part of the game effect is something the fight tool lacks (Burnout; larger armies; waves of reinforcement).
- **Skai (separate)**: no Water-side change moves it, including the dry speed, the flood off, the anti-air floor and both counter-mixes off (0 to 3 of 24). Skai trains 80 to 90 Windrunners and about 24 Rocs per game against Water whatever Water does. This is P-009's cell (kiting, Momentum; Momentum damage 0 gave Water 9 of 72 there).
- **The mechanic's active part is never used**: no Tidecaller is trained in any committed Water cell, and in `even` (Tidecaller asked for as a support unit) none was trained either, because rule SU is off profile-wide (`use_support_units` false). The wave is unmeasured.

## Not checked

- Fresh seeds: every game here is on base seed 9317408256421, the P-012 re-measure's, and the variants were chosen and compared on the same games.
- The Grasper-heavy and Shellback-heavy plans in games (fight tool only), `floodoff` against Fire and Earth, `even` against Fire and Earth, `ocm` against Skai; the extension of anything but `aa` and `wcm` against Fire.
- The wave and the Tidecaller (never trained; rule SU is off profile-wide), `burnout_doused` per game in `aa`, the anti-air plan combined with `dry100`.
- A per-plan counter-mix switch as real code: `wcm` is measured with a scratch runner that gives Water its own profile object; the AI has no such key today.
- Why the opponent's ranged counter-mix wins in games while the fight tool at 1500 gives Water the edge against Fire's real mix: Burnout (P-012), army size (games reach 50 to 65 supply), reinforcement in waves and where the fights happen are candidates; no probe isolates them.
- Skai's win against Water: no Water-side change measured here moves it; the P-009 levers (Momentum, kiting) were not re-run.
- Maps other than `prototype_1v1`; the flood observer on variants (shipped data only, 12 games per cell); `dotnet test`, the fight sweep's design-rule checks, the response suite.

## Files

`make_variants.py`, `run_games.sh`, `run_split.sh`, `splitplay_Program.cs.txt`, `floodobs_Program.cs.txt`, `floodobs.csproj.txt`, `records.py`, `records_out.txt`, `fights_p013.json`, `mixfights.py`, `mixfights_out.txt`, `obs.py`, `obs_ctl.jsonl`, `obs_out.txt`, `analyze_variants.py`, `variants_out.txt`, `variants72_out.txt`, this README. Batch records, logs and data copies stay in the scratchpad.
