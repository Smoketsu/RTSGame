<!-- rts/docs/reports/fire_fp/README.md -->
<!-- Report of the headless playable check (package F-P of rts/docs/specs/fire_faction.md) on main at 737e8df ("Merge Fire F4"): script hashes, one AI game per matchup of the four factions, determinism reruns and one replay. Measurement only: no code, data, test or threshold changed. Part of rts/docs/reports. -->
# Fire F-P: headless playable check

Result: all four script hashes match, all ten AI games are decided with no rejected command other than one `tile_blocked` and one `tile_occupied`, both reruns repeat exactly, and a Fire-versus-Water AI game records and verifies in ReplayCheck (a scratch script, not the P-2 game; see item 4). Nothing failed under the brief's pass rule. The spec's own P-2 wording ("0 rejected commands") is stricter and is not met by two games; see "Findings".

Build: `dotnet build rts/RtsGame.sln -c Release -v q` once (0 errors); every run below used `--no-build`. Seed 20261026 is the spec's information seed; no other seed was used. Scratch files lived outside the repository.

## 1. Script hashes

Command, per script: `dotnet run -c Release --no-build --project rts/tools/BalanceHarness -- --data rts/data --script rts/data/scripts/<file>`

| Script | STATE_HASH | Expected | Match |
| --- | --- | --- | --- |
| smoke.json | e91629021ebc2502 | e91629021ebc2502 | yes |
| economy_smoke.json | 40b4d352b3931f29 | 40b4d352b3931f29 | yes |
| earth_smoke.json | c61e64bdfb128da5 | c61e64bdfb128da5 | yes |
| fire_smoke.json | a74f57dcf9e98b72 | a74f57dcf9e98b72 | yes |

## 2. AI games

All ten pairings of `rts/data/tuning/harness_batch.json` `matchups` involve skai, water, earth or fire; none was missing, so none was skipped.

Game command (one per matchup, `<m>` = the matchup ID):

```
dotnet run -c Release --no-build --project rts/tools/BalanceHarness -- --data rts/data --trace --map prototype_1v1 --matchup <m> --seed 20261026 --profile-a aggressive_s5 --profile-b aggressive_s5 --max-game-seconds 2400 --out <file>
```

`--trace` prints the game's result line (winner, end tick, state hash) and a timeline with per-30-s command counts and rejections. It does not print the mechanic detector counts, so those come from the same game played as game 0 of a one-cell balance run, whose state hash was compared with the trace's hash for every matchup (all ten equal):

```
dotnet run -c Release --no-build --project rts/tools/BalanceHarness -- --data rts/data --balance --profile aggressive_s5 --games 2 --maps prototype_1v1 --matchups <m> --jobs 1 --seed 20261026 --max-game-seconds 2400 --fights-from <fights.jsonl> --out <dir>
```

(`--games` must be at least 2; game 0 is the traced game and game 1 was ignored. The first run, fire_vs_water, played its own fights sweep to make `fights.jsonl`; the other nine reused that file. The fights sweep has no effect on a game.)

Total commands are the sum of the trace's `cmds=` columns over all sample lines, both players (slot 0 + slot 1); the sum of `burnout` commands equals the detector's Burnout count in all five Fire games, which shows the windows cover the whole game. Rejections are the trace's `rejected=` column and the summary's "commands rejected, whole game" line.

| Game (slot 0 vs slot 1) | Winner | End tick | State hash | Commands (slot 0 + slot 1) | Rejected | Pass |
| --- | --- | --- | --- | --- | --- | --- |
| earth_vs_earth | slot 1 (earth) | 9935 | 54d4e816d8e9d0ac | 902 + 2119 | none | pass |
| earth_vs_fire | slot 1 (fire) | 16759 | d21003a31881c726 | 2549 + 2371 | 1: `tile_blocked` (slot 1, window to 300 s) | pass |
| earth_vs_skai | slot 1 (skai) | 10838 | a1831b4303e5fe14 | 931 + 2206 | none | pass |
| earth_vs_water | slot 0 (earth) | 13707 | 32e394cf1cfae457 | 3787 + 2519 | none | pass |
| fire_vs_fire | slot 0 (fire) | 11944 | 5b17d071c816fbfd | 2524 + 2110 | none | pass |
| fire_vs_skai | slot 1 (skai) | 10582 | f128adf3b12f5b64 | 844 + 1950 | 1: `tile_occupied` (slot 0, window to 360 s) | pass |
| fire_vs_water | slot 0 (fire) | 9876 | ecc0ad808363c9c2 | 1712 + 992 | none | pass |
| skai_vs_skai | slot 0 (skai) | 11127 | 96e43d57bcf4e21f | 2172 + 1600 | none | pass |
| skai_vs_water | slot 0 (skai) | 10557 | c51cc32a7055cace | 2531 + 831 | none | pass |
| water_vs_water | slot 0 (water) | 12157 | c1a225458cf971a6 | 2246 + 1661 | none | pass |

All ten ended by a destroyed HQ before the 48000-tick limit (no draw, no time-out). The four Fire hashes equal the ones in `reports/fire_f4/README.md`.

Rejected by kind: the trace records a reason and the window's command kinds, not the kind of the rejected command. Both rejections fall in a window that issued `build_structure`, and `tile_blocked` and `tile_occupied` are placement reasons, so both are taken to be `build_structure` (inferred, not printed). The `fire_f4` report reached the same reading.

Mechanic detector counts (uses by slot, from the harness's detectors; a blank means none counted; the harness has no `grounding` detector, Skai's detectors are `downdraft` and `momentum`; the harness credits `downdraft` and `shield_dome` in earth_vs_skai to slot 0 as printed, not investigated):

| Game | Slot 0 | Slot 1 |
| --- | --- | --- |
| earth_vs_earth | raise_ground 3 | raise_ground 3 |
| earth_vs_fire | raise_ground 7 | burnout 112, scorching 479 |
| earth_vs_skai | raise_ground 3, recast 2, downdraft 5, shield_dome 66 | momentum 1674 |
| earth_vs_water | raise_ground 8 | flood_source 10 |
| fire_vs_fire | burnout 81, scorching 306 | burnout 93, scorching 297 |
| fire_vs_skai | burnout 42, scorching 130 | momentum 1505 |
| fire_vs_water | burnout 61, scorching 280 | flood_source 8 |
| skai_vs_skai | momentum 1347 | momentum 1259 |
| skai_vs_water | momentum 1752 | flood_source 6 (plus drench 26, anti_air_on_water 9) |
| water_vs_water | flood_source 9 | flood_source 9 |

Every game in which Fire plays has both `burnout` and `scorching` counted for each Fire player (the spec's P-2 bar). No `wave` use appears in any game; `recast` appears only in earth_vs_skai.

## 3. Determinism reruns

Same trace command as above, run a second time. Both the result line and (fire_vs_water) the whole trace file are identical.

| Game | End tick, first and second run | State hash, first and second run |
| --- | --- | --- |
| fire_vs_water | 9876 and 9876 | ecc0ad808363c9c2 and ecc0ad808363c9c2 |
| earth_vs_fire | 16759 and 16759 | d21003a31881c726 and d21003a31881c726 |

## 4. Replay

`--trace` cannot write a replay and `--record` needs a script, so the exact P-2 game cannot be recorded without code changes. Instead, a scratch script (not committed) put a Fire Caldera with four Stokers at spawn 0 of `prototype_1v1` (12.5, 12.5) and a Water Grand Shell with four Tenders at spawn 1 (83.5, 83.5), seed 20261026, 48000 ticks, with `aggressive_s5` for both slots from the script's `ai` fields. This is a different game from the P-2 one (the harness's own start differs from this script).

```
dotnet run -c Release --no-build --project rts/tools/BalanceHarness -- --data rts/data --script <scratch>/fw_script.json --record <scratch>/fw.rtsreplay
dotnet run -c Release --no-build --project rts/tools/ReplayCheck -- --data rts/data --replay <scratch>/fw.rtsreplay
```

Recorded: `OUTCOME winner=0 tick=21014`, `STATE_HASH=1bc5673a53884daa`, 7504 commands, 1051 checkpoints. Check: `REPLAY OK final=1bc5673a53884daa`.

## Findings

1. The spec's P-2 text says "0 rejected commands". Two of ten games (earth_vs_fire, fire_vs_skai) each have one rejected placement. The brief's pass rule accepts these (a depot ordered onto a fogged site); the spec's wording does not, and the coordinator decides which stands. No Burnout command was rejected in any game.
2. Skai and Water's active abilities are barely used: no `wave` use in any game, `drench` only in skai_vs_water. Not part of this check; stated for the record.

## Not checked

- The F-M bars (FB-1 to FB-11): one game per matchup is not a measurement, and win rates are not claimed.
- Anti-air share, worker losses and openings drawn (FB-7, FB-8, FB-10): one game each.
- The exact P-2 game as a replay (needs a recorder in `--trace`, a code change); the replay is of a scratch-script game.
- P-1's trace clause (0 rejected, `ground_scorched`, `burnout_started`, `burnout_ended` events in `fire_smoke`): only the hash was checked (once).
- Rejected-command kind is inferred from the reason, not read.
- Other seeds, other maps, the other profiles, and any seed beyond 20261026.
- Total command counts are summed from sample lines, not read from a counter.
- P-4 (the Unity hand-off text, STATUS.md) and anything in Unity.
- The test suite (another process owns it).
