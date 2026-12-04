<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 7701042219, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 194e5eb8e8564b47; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | skai |
| --- | --- | --- |
| earth | seat - | 0/72 [0.0, 5.1] (distinct 72) |
| skai | 72/72 [94.9, 100.0] (distinct 72) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_siege | earth_standard |
| --- | --- | --- |
| earth_siege | - | - |
| earth_standard | - | - |

### earth (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| earth_siege | 0/5 [0.0, 43.4] (distinct 5) | 0/7 [0.0, 35.4] (distinct 7) | 0/7 [0.0, 35.4] (distinct 7) | 0/3 [0.0, 56.2] (distinct 3) |
| earth_standard | 0/12 [0.0, 24.3] (distinct 12) | 0/12 [0.0, 24.3] (distinct 12) | 0/18 [0.0, 17.6] (distinct 18) | 0/8 [0.0, 32.4] (distinct 8) |

### skai (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| skai_air | - | - | - | - |
| skai_fast_expand | - | - | - | - |
| skai_standard | - | - | - | - |
| skai_windrunner_pressure | - | - | - | - |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth | earth_siege | 22 | 0.306 | 0 | 0 | 0 | 22 | 0 |
| earth | earth_standard | 50 | 0.694 | 0 | 0 | 0 | 50 | 0 |
| skai | skai_air | 17 | 0.236 | 0 | 0 | 0 | 17 | 17 |
| skai | skai_fast_expand | 19 | 0.264 | 0 | 0 | 0 | 19 | 19 |
| skai | skai_standard | 25 | 0.347 | 0 | 0 | 0 | 25 | 25 |
| skai | skai_windrunner_pressure | 11 | 0.153 | 0 | 0 | 0 | 11 | 11 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 72 | 72 | 1.000 |
| earth | earth.column_cluster | 72 | 72 | 1.000 |
| earth | earth.forge_ring | 72 | 72 | 1.000 |
| earth | earth.gravity_spire | 72 | 72 | 1.000 |
| earth | earth.guardian | 28 | 72 | 0.389 |
| earth | earth.lancer | 70 | 72 | 0.972 |
| earth | earth.quarry_hub | 72 | 72 | 1.000 |
| earth | earth.resonance_vault | 52 | 72 | 0.722 |
| earth | earth.sentinel | 72 | 72 | 1.000 |
| earth | earth.shaping_structure | 71 | 72 | 0.986 |
| earth | earth.siege_beast | 8 | 72 | 0.111 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 35 | 72 | 0.486 |
| earth | earth.siege_beast_plans | 19 | 72 | 0.264 |
| skai | skai.perch_depot | 72 | 72 | 1.000 |
| skai | skai.perch_tower | 72 | 72 | 1.000 |
| skai | skai.roc_rider | 72 | 72 | 1.000 |
| skai | skai.roost | 72 | 72 | 1.000 |
| skai | skai.storm_spire | 72 | 72 | 1.000 |
| skai | skai.stormcaller | 34 | 72 | 0.472 |
| skai | skai.talon_archer | 72 | 72 | 1.000 |
| skai | skai.thunderhead | 58 | 72 | 0.806 |
| skai | skai.wind_baffle | 0 | 72 | 0.000 |
| skai | skai.wind_gate | 0 | 72 | 0.000 |
| skai | skai.windrunner | 72 | 72 | 1.000 |
| skai | skai.windspire | 72 | 72 | 1.000 |
| skai | skai.stormcaller_plans | 66 | 72 | 0.917 |
| skai | skai.thunderhead_plans | 72 | 72 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | downdraft | 62 | 72 | 0.861 |
| earth | splash | 8 | 72 | 0.111 |
| skai | splash | 52 | 72 | 0.722 |
| earth | shield_dome | 28 | 72 | 0.389 |
| skai | momentum | 72 | 72 | 1.000 |
| earth | wall | 0 | 72 | 0.000 |
| skai | wall | 0 | 72 | 0.000 |
| earth | gate | 0 | 72 | 0.000 |
| skai | gate | 0 | 72 | 0.000 |
| earth | static_defence | 72 | 72 | 1.000 |
| skai | static_defence | 72 | 72 | 1.000 |
| earth | expansion | 72 | 72 | 1.000 |
| skai | expansion | 72 | 72 | 1.000 |
| earth | rare | 72 | 72 | 1.000 |
| skai | rare | 72 | 72 | 1.000 |
| earth | hq_move | 27 | 72 | 0.375 |
| skai | hq_move | 71 | 72 | 0.986 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| skai | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| skai | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 11 | 72 | 0.153 |
| skai | cycle_pick | 28 | 72 | 0.389 |
| earth | raise_ground | 27 | 72 | 0.375 |
| earth | recast | 43 | 72 | 0.597 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 72 | 345 | 143 |
| earth | 600 | 25 | 45 | 189 |
| earth | 900 | 0 | - | - |
| skai | 300 | 72 | 450 | 195 |
| skai | 600 | 25 | 960 | 390 |
| skai | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 35 | 14 | 120 | 7 | 188.5 | 347.5 | 1590 |
| skai cross | 72 | 3 | 1 | 22 | 0 | 685.5 | 452.5 | 1772.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 71 | 336 | 9 | 4 |
| skai cross | 72 | 14 | 404 | 2 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1295 | 12 | 1 | 31 |
| earth cross | 300 | 72 | 4 | 1360 | 1590 | 17 | 2 | 49.5 |
| earth cross | 450 | 68 | 5.5 | 1870 | 1522.5 | 18 | 3 | 78 |
| skai cross | 180 | 72 | 4 | 1050 | 1255 | 12.5 | 2 | 44 |
| skai cross | 300 | 72 | 7 | 2100 | 1772.5 | 30 | 3 | 70.5 |
| skai cross | 450 | 68 | 12 | 3600 | 2140 | 60 | 5 | 99 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 10 of 54 items below 0.100: earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, earth/wall 0.000, skai/wall 0.000, earth/gate 0.000, skai/gate 0.000, earth/hq_last_stand 0.000, skai/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@600s common=45 rare=189, skai@300s common=450 rare=195, skai@600s common=960 rare=390
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
