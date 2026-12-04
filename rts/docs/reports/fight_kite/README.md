<!-- rts/docs/reports/fight_kite/README.md: measurement of the opt-in fight-tool kite control (P-009 option A support, roster_numbers_1 Q-2): each other faction's AI army mix against Skai's, kiting off against on for the Windrunner and Talon Archer; information only, no tuning, no bars; summaries only. -->
# Fight-tool kite control: measurement (4 Dec 2026)

## The control

Opt-in, default off. A fight settings file may list `kite_units` (unit IDs, either seat) plus five values copied from `data/ai/aggressive_s5.json`: `kite_interval_seconds` 0.5 (the AI's think interval), `kite_trigger_tiles` 3, `kite_step_tiles` 3, `kite_min_range_gap_tiles` 2, `kite_speed_ratio_min` 0.8. Without `kite_units` (or with an empty list) the fight is unchanged; the five values are then not read.

Every 0.5 s, `FightRunner.Kite` looks at each listed ranged unit and applies the AI's rule D.6.2 (`AiBrainFight.TryKite`): if an armed enemy that can hit its layer is within 3 tiles, its weapon range exceeds that enemy's by 2 tiles and its speed is at least 0.8 of the enemy's, it submits an ordinary `MoveUnitCommand` 3 tiles directly away from the nearest such enemy (ties to the lower ID), kept 0.5 tiles inside the arena. Everything else stays the existing attack-move control (opening order, idle re-targeting every `reissue_seconds`), so the kiter shoots again when the re-target sends it back. No simulation state is touched other than through `Submit`.

Files: `rts/tools/BalanceHarness/FightRunner.cs` (`Kite`), `FightSettings.cs` (keys), new settings file `rts/data/scripts/fights/fire_faction_kite.json` (a copy of `fire_faction.json` plus the kite keys for `skai.windrunner` and `skai.talon_archer`). `scripts/` is skipped by `DataLoader` (`ScriptsFolder`), so the new file is outside the content digest, and no existing data file was touched.

## Off-by-default identity

`--fights --fight-settings data/scripts/fights/fire_faction.json` (1800 fights) on `origin/main` (`5aaec7f`) before the change and on the branch after it: `fights.jsonl`, `fights.md` and `hq_floor.jsonl` are byte-identical (`cmp`); SHA-256 of `fights.jsonl` `cf3cee80a79bfa1853d7c055440b27d81649afb3975ce6ce0810ad774bfafbde` both times.

## Commands

```
dotnet run -c Release --project rts/tools/BalanceHarness -- --data rts/data --fights --fight-settings rts/data/scripts/fights/fire_faction.json --out <dir_off>
dotnet run -c Release --project rts/tools/BalanceHarness -- --data rts/data --fights --fight-settings rts/data/scripts/fights/fire_faction_kite.json --out <dir_on>
```

Seed: the file's own `base_seed` 20261118 (the sweep default), no `--seed`. Records read: `flat/<value>/<x>_ai_mix/skai_ai_mix` and the swapped-seat fight, army values 750, 1200 and 1500. Margin = the other faction's value left minus Skai's value left, mean of the two seats; positive means the other faction wins. In the kite-on sweep 138 of 1800 fights changed (state hash).

## Margin of each faction's AI mix against `skai_ai_mix`

| Army value | Faction mix | Kiting off | Kiting on |
| --- | --- | --- | --- |
| 750 | `water_ai_mix` | +0.702 | +0.426 |
| 750 | `earth_ai_mix` | +0.778 | +0.605 |
| 750 | `fire_ai_mix` | +0.790 | +0.691 |
| 1200 | `water_ai_mix` | +0.906 | +0.734 |
| 1200 | `earth_ai_mix` | +0.778 | +0.605 |
| 1200 | `fire_ai_mix` | +0.790 | +0.691 |
| 1500 | `water_ai_mix` | +0.684 | +0.562 |
| 1500 | `earth_ai_mix` | +0.308 | **-0.287** (Skai wins in both seats) |
| 1500 | `fire_ai_mix` | +0.336 | +0.218 |

Readings (measured): kiting lowers every margin; at 1500 the Earth mix goes from a win to a loss (Bruiser share 11 of 13 units), the Fire mix keeps most of its margin and Water keeps +0.56. The 1500 off figures equal the proposal's P-009 section 4 numbers (+0.336 Fire, +0.308 Earth). Earth and Fire read the same at 750 and 1200 (identical margins to three decimals), which I did not investigate. Limits: the arena is the file's 48 x 32 tiles, so a kiter reaches the edge sooner than in a game; the AI's other orders (stance, fall-back, focus fire) are not reproduced; no bar is attached.
