<!-- rts/docs/reports/earth_first/README.md -->
<!-- Report of package E-M (measurement only) of rts/docs/specs/earth_faction.md: bars EB-1 to EB-6 with measured values, then the AI cells as information. Part of rts/docs/reports/earth_first. -->
# Earth first measurement (E-M)

Branch `review/earth-em`, started from `origin/main` at `23ea3e9` (E1 to E5 merged; Attunement on). Release build. No change to code, data, weights, thresholds, bars or keys: the only new input is the settings file `rts/data/scripts/fights/earth_faction.json` (see Deviations). Raw files are in this folder.

## Bars (EB-1 to EB-6, as written in the spec)

Margin = Earth's value left minus the enemy's, mean of both seats (range -1 to +1). Analysis: `bars.py` (output `bars_out.txt`) over `sweep/fights.jsonl` and `sweep/hq_floor.jsonl`.

| ID | Bar | Measured | Result |
| --- | --- | --- | --- |
| EB-1 | Lancer against Roc at 1500: Earth wins both seats, mean +0.10 to +0.35 | both seats won (+0.322, +0.355), mean **+0.339** | **PASS** (0.011 under the cap) |
| EB-2 | Bruiser against Pummeler at 1500: mean -0.10 to +0.35 | seats +0.328, +0.303, mean **+0.316** | **PASS** |
| EB-3 | Pummeler beats the Sentinel in both seats at 1500 | Pummeler won both seats (Sentinel margin -0.547 and -0.565, mean -0.556) | **PASS** |
| EB-4 | Rule 4 holds for all five Earth combat units at 1500 (wins and loses at least one cross-faction pair) | Sentinel 5 won / 6 lost, Bruiser 7 / 4, Lancer 7 / 4, Guardian 4 / 7, Siege Beast 7 / 4 (unit pairs, mean of seats, mismatched fights left out) | **PASS** |
| EB-5 | `earth_ai_mix` against two sets of each existing mix at 1500: mean -0.35 to +0.35 | against `skai_ai_mix` seats +0.298, +0.318, mean **+0.308**; against `water_ai_mix` seats -0.136, -0.256, mean **-0.196** | **PASS** |
| EB-6 | No Earth attacker kills a Rooted HQ in under 15 s; the Rooted Titan fails only against attackers that also fail against the Great Aerie | lowest Earth time 16.8 s (15 Bruiser against the Great Aerie); against the Titan lowest 22.1 s (Bruiser). Titan below 15 s: Thunderhead x7 12.6 s, Brinecaster x15 9.0 s, Leviathan x7 3.0 s; the Great Aerie fails against those three too (8.4, 6.55, 3.0 s). Stormcaller x10 is 15.15 s on the Titan (passes) | **PASS** |

All six bars pass. Margins are close to a bound on EB-1 (+0.339 of +0.35), EB-2 (+0.316 of +0.35) and EB-5 against Skai (+0.308 of +0.35); the spec's note says one revision round is allowed, none is needed on these numbers. EB-5 detail: the 750 and 1200 values of the settings are mismatched for the mixes (the recipe repeats in whole sets), so those rows are flagged `mismatch` and are not used; at 1200 the `water_ai_mix` pair equals the 1500 pair (the same two armies fight).

Held-out 1200: played (`army_value` 1200 in `sweep/fights.jsonl`), read by no bar; the spec names no comparison for it.

Tool check lines of the sweep (`log_sweep.txt`): `rule1_no_immunity` PASS, `rule4_no_dominant_unit` PASS; `rule2`, `rule3`, `rule4_every_unit_wins` (Stormcaller), `rule5_two_answers`, `rule6_hq_floor` (Skai Stormcaller x10 against the Great Aerie, 11.0 s) and `matchups_agree` (no `matchups.json` entries for the Earth units yet) FAIL, (the first five also fail without Earth in the sweep per the E1 report; not re-checked here); none of these is an EB bar. `FIGHTS fights=1026 decided=1012 stalemates=13 unresolved=1 mismatched=136`, spot check 2 fights 0 mismatches.

## Commands

From the repository root, Release build.

- Sweep (40 s): `dotnet run -c Release --project rts/tools/BalanceHarness -- --data rts/data --fights --fight-settings rts/data/scripts/fights/earth_faction.json --out rts/docs/reports/earth_first/sweep` (log `log_sweep.txt`). Base seed in the settings is the sweep default 20261118 (fights are deterministic, spec 4.1).
- AI cells, `RTS_CHUNK_GAMES=1`, `RTS_WORKER_CACHE=<scratch>`, `--jobs 4`: `--data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 20261205 --jobs 4 --out rts/docs/reports/earth_first/<cell>`:
  - `earth_vs_earth`, 24 games (236 s)
  - `earth_vs_skai`, 72 games (484 s)
  - `earth_vs_water`, 72 games (1386 s)
- Analysis: `python3 bars.py > bars_out.txt`, `python3 info.py > info_out.txt` (run in this folder).

## Seed

Base seed **20261205**. Check: for every branch from `git branch -r` (140 after `git fetch`), `git grep -q -w 20261205 <branch>`; 0 branches contain it (the same check finds the seed 20261203 on 21 branches, so the check works). It is not 20261128, 20261219 or 20261223, nor one of the spent seeds 5551, 20261117, 20261127, 20261201, 20261203, 20261209, 20261213, 31337, 8086. Each cell ran once.

## AI cells (information, not a gate)

Profile `aggressive_s5` both slots, `prototype_1v1`, factions swap on odd games. Reports: `<cell>/balance.md`, `balance.jsonl`.

| Cell | Result | Game length (median end tick) |
| --- | --- | --- |
| earth_vs_skai (72) | **Skai wins 72 of 72** (Earth 0; Wilson 94.9 to 100) | 11239 |
| earth_vs_water (72) | **Earth wins 66 of 72** (Water 6; Wilson 83.0 to 96.1) | 11520 |
| earth_vs_earth (24) | slot 0 wins 7 of 24 (seat effect, Wilson 14.9 to 49.2) | 11651 |

Reading rule (stated in the spec before the run): Skai wins at least 60 of 72 against Earth reads as **general**. Skai won 72, so by the rule the loss reads as general (mobility and the kite favour Skai against a slower faction). The spec's caveats stand: the plan is untuned and Bruiser-led, and with `use_casts` off the Spire never grounds, so a Skai air win may be the plan and not the faction. Earth beating Water 66 of 72 shows the Earth plan is not simply broken.

`checks_passed=1 of 4` in all three cells (`balance_use`, `balance_predictor`, `balance_unspent` fail: Earth's Siege Beast, Stone Wall, Stone Gate, Shaping Structure are never used; predictor accuracy 0.693); these are the harness checks, not bars.

## Information items

**Army composition Earth actually trained** (share of combat units trained, summed over the 72 games, quarriers excluded; plan weights are Bruiser 55, Sentinel 5, Lancer 5, Guardian 0, Siege Beast 0, i.e. 85 / 8 / 8 percent). From `info_out.txt`:

| Matchup | Bruiser | Lancer | Sentinel | Guardian | Siege Beast |
| --- | --- | --- | --- | --- | --- |
| Earth against Skai | 47.6 % (median 34 per game) | 41.8 % (31) | 8.4 % (6) | 2.3 % (34 of 72 games build some) | 0 |
| Earth against Water | 49.7 % (48) | 43.9 % (40) | 6.2 % (6) | 0.2 % (8 of 72 games) | 0 |
| Earth against Earth (24 games, 48 slots) | 35.6 % (32) | 53.8 % (49) | 10.6 % (10.5) | 0 | 0 |

So the plan's 55/5/5 weights are overridden by `use_counter_mix` as known: the Lancer is trained about as much as the Bruiser. The Siege Beast is never built. Skai's army was 4508 Windrunner, 1371 Roc Rider, 949 Talon, 126 Thunderhead, 28 Stormcaller in 72 games (about 19 Rocs per game), which explains the Lancer share against Skai.

**Does Recasting add effective parallel production?** Not measurable in these games: the AI never builds a Shaping Structure (its completed structures are Forge Ring, Column Cluster, Quarry Hub and Gravity Spire only) and never submits `recast_unit`. By the data: the Shaping Structure trains nothing (no `trains` key); a recast converts a unit that already exists, on the station's own queue (up to 5, one at a time), and `supply_cap` is checked, so it adds conversion throughput (changing the army's composition without a Forge Ring slot) but no new units or supply. That reading is from the data, not from a game.

**Is Earth's loss to Skai kite-driven?** Not shown by this data. The records carry no kite or per-weapon damage counter, so kiting cannot be isolated. What the records do show: Earth's army supply is far behind (median 12 / 16 / 24 at 180 / 300 / 450 s against Skai's 14 / 32 / 62), Earth loses a median 32.5 workers per game (Skai 2; 6 before the overrun, so most are lost after the army is already beaten), and the overrun comes at a median 315.5 s. Against Water the same Earth plan holds 34 supply at 300 s and 62 at 450 s and wins. The no-kite fight tool gives `earth_ai_mix` +0.308 against `skai_ai_mix`, yet the AI games are 0 of 72, so something the fights lack decides them (kiting, air raids on workers, Skai's economy, Bruisers that cannot hit the 19 Rocs per game) but this run does not separate them. It looks at least as much like an air-and-economy loss as a kite loss. Per spec Q-10 the composition is revisited before any unit number changes; a trace run on one game (`--trace`) with kite counters would be the next measurement.

**How often the AI uses `raise_ground` and `recast_unit`: never.** `SkirmishAiController` has no code that issues either command, the plan sets `support_units` to `{}`, and none of the 168 game records contain `raise_ground`, `recast` or `ground_raised`. The Earth AI does build the Gravity Spire (static defence, 2 in the first game) but with `use_casts` false it never casts grounding.

## Deviations and notes

- **Settings file did not exist.** The spec names `rts/data/scripts/fights/earth_faction.json` but it was not in the repository. I created it as a copy of `fights.json` with the five Earth combat units added to `units`, the three compositions (`skai_ai_mix`, `water_ai_mix`, `earth_ai_mix` = 11 Bruiser, 1 Lancer, 1 Sentinel), and one flat case with army values 750, 1200 (held out) and 1500; the other keys are unchanged. The spec says "Run after E2" and `fights.json` keys all come from the existing file. It lives under `scripts/`, so it is outside the content digest.
- `earth_ai_mix` is "two sets" of the existing mix through the tool's own scaling at 1500 (it gives 1600 against 1630); nothing extra was configured.
- Margins of one bar (EB-1, +0.339) are inside the band by 0.011; the spec fixed the bar before the run, so it is PASS as written.
- EB-4 uses the spec 4.2 definition (wins and loses at least one cross-faction pair on the mean of both seats); the tool's own `rule4_every_unit_wins` check is Stormcaller only, same as before Earth.

## Files

`sweep/` (`fights.jsonl`, `fights.md`, `hq_floor.jsonl`), `earth_vs_skai/`, `earth_vs_water/`, `earth_vs_earth/` (each `balance.jsonl`, `balance.md`, `fights/`), `log_*.txt`, `bars.py`, `bars_out.txt`, `info.py`, `info_out.txt`, this README.
