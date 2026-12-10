<!-- rts/docs/reports/p012_remeasure/README.md -->
<!-- Re-measure of P-012 option A (a drench hit ends a Fire unit's Burnout, key burnout_doused_by_damage_type in tuning/fire.json) on a fresh base seed 9317408256421: fire_vs_water 72 games against the bars of P-012 section 5, a paired control with dousing switched off, and the collateral cells fire_vs_skai, earth_vs_fire and fire_vs_fire. Measurement only; nothing under rts/src, rts/data or rts/tests changed. Part of rts/docs/reports/p012_remeasure. -->
# P-012 option A: re-measure on a fresh seed (10 Dec 2026)

Run on `main` at `dc66932` ("Merge P-012 option A: drench hits end Burnout"), Release build, .NET 8, 4 cores. **No code, data, test, bar, threshold, seed list or profile was changed; nothing was tuned.** Profile `aggressive_s5` in both slots, map `prototype_1v1`, factions swap seats on odd games. The scratch data copy differs from `rts/data` in one line (`tuning/fire.json`: `"burnout_doused_by_damage_type": ""`, checked with `diff -r`).

## Result in one paragraph

**The Water half of FB-9 fails: Fire wins 66 of 72, the bar is 12 to 60.** The rule works as built (Burnout is doused in every one of the 72 games, 18.9 times per game), but against the same games with dousing off it moved only 2 Fire wins (68 without, 66 with; 4 games turned to Water, 2 to Fire, sign test p 0.69, not significant). The collateral check is clean: all 72 games of the three other Fire cells are identical in result, end tick and play signature with and without dousing.

## Seed

Base seed **9317408256421** (new; not in the spent list, not 20261128, 20261219 or 20261223).

- **Derived-seed check.** `seedcheck/SeedFreshness.cs.txt` with `seedcheck/seedchk.csproj.txt` compiles the real `rts/tools/BalanceHarness/SeedDerivation.cs` and calls `SeedDerivation.GameSeed(base, "prototype_1v1", cell, g)`. The game index is XORed into the base seed, so seeds that differ only in low bits replay each other. For the four cells run here (`fire_vs_water` 72, `fire_vs_skai`, `earth_vs_fire`, `fire_vs_fire` 24 each) the derived seeds were compared with those of every spent base seed (5551, 20261117, 20261127, 20261201, 20261203, 20261205, 20261207, 20261209, 20261211, 20261213, 31337, 8086, 6150241, 20261026, 20261118, 7701042219, and the three never-use seeds 20261128, 20261219, 20261223) for game indices 0 to 255. Output: **0 overlaps in all four cells**, every cell's derived seeds distinct (this includes 7701042219 and 20261211, as asked). Positive control, same program: 20261207 against 20261205 on `earth_vs_skai` shares 72 of 72 derived seeds, so the comparison does detect replays.
- **Seed text on origin.** After `git fetch -q origin`, `git grep -l 9317408256421` over every `refs/remotes/origin/*` ref printed nothing (positive control: the spent seed 20261211 matched 85 refs).

## Commands

From the repository root. Build once: `dotnet build rts/RtsGame.sln -c Release -v q` (0 errors; `dotnet test` was not run). `<S>` is the scratch folder `/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/p012_remeasure`.

- Cells, for each `<cell>:<games>` and `<data>` = `rts/data` (tag `on`) or `<S>/data_off` (tag `off`): `RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<S>/cache_<tag> dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data <data> --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <games> --seed 9317408256421 --jobs 4 --out <S>/<tag>/<cell>` (the form of `remeasure_p009_p011/run_cells.sh`). Order for both tags: `fire_vs_water:72 fire_vs_skai:24 earth_vs_fire:24 fire_vs_fire:24`. Batch times: `fire_vs_water` about 1000 s (shipped) and 1215 s (off); the 24-game cells 120 to 180 s each.
- Rejected commands: `python3 rts/docs/reports/p012_remeasure/rej_p012.py rts/data 9317408256421 <S>/tr <S>/rej_on_fire_vs_water.jsonl fire_vs_water:72` re-plays each of the 72 games with `--trace --seed 9317408256421 --game <g> --profile-a aggressive_s5 --profile-b aggressive_s5 --max-game-seconds 2400` and reads the trace line "commands rejected, whole game". **The winner of all 72 re-played games equals the batch record (0 mismatches).**
- Tables: `python3 rts/docs/reports/p012_remeasure/analyze_p012.py <S> > analysis_out.txt` (output committed beside this file).
- Definitions: Wilson intervals are 95 percent. The sign test is exact, two-sided, over games where the result differs. `burnout_doused` is the harness detector of that name (`MechanicDetectors`, counted for the Fire unit's owner; the Water slot shows 0 in every game, as it must). Fire wins by opening are counted by the opening Fire's slot drew.

## 1. fire_vs_water, shipped data (72 games)

| Quantity | Value | Previous (7701042219, before option A) |
| --- | --- | --- |
| Fire wins | **66** of 72 (Wilson 83.0 to 96.1); Water 6; undecided 0 | 67 (84.8 to 97.0) |
| Median end tick | 11290 | 11005.5 |
| `burnout_doused` per Fire slot-game | mean 18.9, median 18.5, min 1, max 52; at least once in **72 of 72** games | n/a |
| Doused per Burnout cast (sums) | 0.256 | n/a |
| Burnout casts per Fire slot-game | mean 74.0, median 71.5, min 42; use share 1.000 | mean 73.0, median 66, min 42 |
| Water army supply at 450 s (median) | 29 (dousing off: 28) | 29 |
| Fire army supply at 450 s (median) | 65 (off: 66) | 64 |
| Fire wins by opening | standard 25 of 26, pressure 19 of 22, artillery tech 22 of 24 | 26 of 26, 23 of 23, 18 of 23 |
| Rejected commands, Fire slot (whole games) | `field_depleted` 975, `tile_blocked` 6, `tile_occupied` 5 | 262, 5, 0 |
| Rejected commands, Water slot | `tile_blocked` 6 | `field_depleted` 1510, 4, 1 |

The previous column is a different seed, so it is context, not a paired comparison.

## 2. Paired control: same 72 games, dousing off

| | Fire wins | Median end tick | Doused events | Burnout casts (median) |
| --- | --- | --- | --- | --- |
| Shipped (dousing on) | 66 | 11290 | 1363 (all 72 games) | 71.5 |
| Dousing off (`""`) | **68** (Wilson 86.6 to 97.8) | 11207.5 | 0 | 68.5 |

- Games where the winner differs: **6 of 72**. Fire won only with dousing off in **4**, only with dousing on in **2**. Sign test two-sided **p = 0.69**.
- No game has the same end tick or the same play signature in the two runs (0 of 72 each): the rule changes every game, even where it does not change who wins.
- Content digests: shipped `c659d87052519dd5`, off `bda54fc40126139f` (they differ by the data change, as expected).

So on games not used to choose the option, dousing lowers Fire's win count by 2 of 72 (a fall of about 3 percentage points), inside noise. The proposal's estimate for option A was 50 to 62; the control says 68 without it and 66 with it.

## 3. Collateral: shipped against dousing off (24 games each)

| Cell | Games | Games differing in result, end tick or play signature | State hashes differing | Doused events (shipped) | First-named side's wins |
| --- | --- | --- | --- | --- | --- |
| fire_vs_skai | 24 | **0** | 24 (expected: data digest) | 0 | Fire 5 |
| earth_vs_fire | 24 | **0** | 24 (expected) | 0 | Earth 11 |
| fire_vs_fire | 24 | **0** | 24 (expected) | 0 | slot 0 9 |

No game differs. The rule never fires outside Fire against Water here.

## Bars (P-012 section 5; measured against the threshold as written)

| Bar | Threshold | Measured | Result |
| --- | --- | --- | --- |
| 1. FB-9, Water half | `fire_vs_water` Fire wins 12 to 60 of 72 | **66** | **FAIL** (6 above the cap) |
| 2. No collateral (option A) | same result, end tick and play signature per game | `fire_vs_skai`, `earth_vs_fire`, `fire_vs_fire`: 0 differing games in 24 each | **PASS for the three cells run**; `fire_vs_skai` and `earth_vs_fire` were run at 24, not the 72 the bar names; `earth_vs_water` and `water_vs_water` were **not run** (task scope), so the bar is **not fully checked** |
| 3. The rule fires | `burnout_doused` in at least 54 of 72 Fire slot-games, median reported | **72 of 72**, median 18.5 per game | **PASS** |
| 4. FB-11 | use share at least 0.9, median casts at least 3, no `insufficient_health` | `fire_vs_water`: **1.000**, **71.5**, none in the 72 traces. `fire_vs_skai` use share and casts not computed here (24-game run only checked for identity with dousing off) | **PASS in `fire_vs_water`; `fire_vs_skai` not checked** |
| 5. Information | Water army at 450 s, Fire wins by opening | Water 29; standard 25 of 26, pressure 19 of 22, artillery tech 22 of 24 | reported |

FB-9's Skai half was not part of this task.

## What was not checked

- `earth_vs_water` (24) and `water_vs_water` (24) of bar 2, and `fire_vs_skai` and `earth_vs_fire` at 72 games (24 run). Those two water cells contain no Fire unit, so the rule cannot act there by construction, but it was not measured.
- FB-11 in `fire_vs_skai` and FB-9's Skai half.
- Why dousing moves so little: not investigated. Doused bursts are 0.256 of casts, but no per-fight timeline or traced game was read; whether the first Spoutling or Turret hit comes late, or whether the douse only lands after most of the damage is dealt, is not known.
- Anything beyond one fresh seed and `aggressive_s5` on `prototype_1v1`; no other option (B, C) was run.
- `dotnet test` (not run; code and tests unchanged); the analysis scripts were not unit-tested.
- The proposal's 24-game Burnout-off probe (18 of 24) is on other games; this control is dousing off, not Burnout off.

## Files

`README.md`, `analysis_out.txt`, `analyze_p012.py`, `rej_p012.py`, `seedcheck/SeedFreshness.cs.txt`, `seedcheck/seedchk.csproj.txt`. Raw `balance.jsonl` records, logs and the scratch data copy stay in `<S>`.
