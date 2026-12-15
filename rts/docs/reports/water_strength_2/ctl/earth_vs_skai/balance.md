<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest c659d87052519dd5; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | skai |
| --- | --- | --- |
| earth | seat - | 0/24 [0.0, 13.8] (distinct 24) |
| skai | 24/24 [86.2, 100.0] (distinct 24) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_siege | earth_standard |
| --- | --- | --- |
| earth_siege | - | - |
| earth_standard | - | - |

### earth (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| earth_siege | 0/2 [0.0, 65.8] (distinct 2) | 0/2 [0.0, 65.8] (distinct 2) | 0/1 [0.0, 79.3] (distinct 1) | 0/1 [0.0, 79.3] (distinct 1) |
| earth_standard | 0/3 [0.0, 56.2] (distinct 3) | 0/5 [0.0, 43.4] (distinct 5) | 0/5 [0.0, 43.4] (distinct 5) | 0/5 [0.0, 43.4] (distinct 5) |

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
| earth | earth_siege | 6 | 0.250 | 0 | 0 | 0 | 6 | 0 |
| earth | earth_standard | 18 | 0.750 | 0 | 0 | 0 | 18 | 0 |
| skai | skai_air | 5 | 0.208 | 0 | 0 | 0 | 5 | 5 |
| skai | skai_fast_expand | 7 | 0.292 | 0 | 0 | 0 | 7 | 7 |
| skai | skai_standard | 6 | 0.250 | 0 | 0 | 0 | 6 | 6 |
| skai | skai_windrunner_pressure | 6 | 0.250 | 0 | 0 | 0 | 6 | 6 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 24 | 24 | 1.000 |
| earth | earth.column_cluster | 24 | 24 | 1.000 |
| earth | earth.forge_ring | 24 | 24 | 1.000 |
| earth | earth.gravity_spire | 24 | 24 | 1.000 |
| earth | earth.guardian | 6 | 24 | 0.250 |
| earth | earth.lancer | 23 | 24 | 0.958 |
| earth | earth.quarry_hub | 24 | 24 | 1.000 |
| earth | earth.resonance_vault | 14 | 24 | 0.583 |
| earth | earth.sentinel | 24 | 24 | 1.000 |
| earth | earth.shaping_structure | 24 | 24 | 1.000 |
| earth | earth.siege_beast | 1 | 24 | 0.042 |
| earth | earth.stone_gate | 0 | 24 | 0.000 |
| earth | earth.stone_wall | 0 | 24 | 0.000 |
| earth | earth.guardian_plans | 9 | 24 | 0.375 |
| earth | earth.siege_beast_plans | 4 | 24 | 0.167 |
| skai | skai.perch_depot | 24 | 24 | 1.000 |
| skai | skai.perch_tower | 24 | 24 | 1.000 |
| skai | skai.roc_rider | 24 | 24 | 1.000 |
| skai | skai.roost | 24 | 24 | 1.000 |
| skai | skai.storm_spire | 24 | 24 | 1.000 |
| skai | skai.stormcaller | 10 | 24 | 0.417 |
| skai | skai.talon_archer | 24 | 24 | 1.000 |
| skai | skai.thunderhead | 17 | 24 | 0.708 |
| skai | skai.wind_baffle | 0 | 24 | 0.000 |
| skai | skai.wind_gate | 0 | 24 | 0.000 |
| skai | skai.windrunner | 24 | 24 | 1.000 |
| skai | skai.windspire | 24 | 24 | 1.000 |
| skai | skai.stormcaller_plans | 20 | 24 | 0.833 |
| skai | skai.thunderhead_plans | 23 | 24 | 0.958 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | downdraft | 22 | 24 | 0.917 |
| earth | splash | 1 | 24 | 0.042 |
| skai | splash | 15 | 24 | 0.625 |
| earth | shield_dome | 6 | 24 | 0.250 |
| skai | momentum | 24 | 24 | 1.000 |
| earth | wall | 0 | 24 | 0.000 |
| skai | wall | 0 | 24 | 0.000 |
| earth | gate | 0 | 24 | 0.000 |
| skai | gate | 0 | 24 | 0.000 |
| earth | static_defence | 24 | 24 | 1.000 |
| skai | static_defence | 24 | 24 | 1.000 |
| earth | expansion | 24 | 24 | 1.000 |
| skai | expansion | 24 | 24 | 1.000 |
| earth | rare | 24 | 24 | 1.000 |
| skai | rare | 24 | 24 | 1.000 |
| earth | hq_move | 7 | 24 | 0.292 |
| skai | hq_move | 23 | 24 | 0.958 |
| earth | hq_last_stand | 0 | 24 | 0.000 |
| skai | hq_last_stand | 0 | 24 | 0.000 |
| earth | core_capture | 24 | 24 | 1.000 |
| skai | core_capture | 24 | 24 | 1.000 |
| earth | cycle_pick | 0 | 24 | 0.000 |
| skai | cycle_pick | 12 | 24 | 0.500 |
| earth | raise_ground | 6 | 24 | 0.250 |
| earth | recast | 10 | 24 | 0.417 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 24 | 290 | 139 |
| earth | 600 | 7 | 40 | 250 |
| earth | 900 | 0 | - | - |
| skai | 300 | 24 | 540 | 175 |
| skai | 600 | 7 | 1935 | 445 |
| skai | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 24 | 33 | 12.5 | 113 | 7 | 186 | 290 | 1450 |
| skai cross | 24 | 3 | 1 | 21 | 0 | 721.5 | 555 | 1825 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 24 | 24 | 322.5 | 8.5 | 5 |
| skai cross | 24 | 6 | 406 | 2 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 24 | 2 | 680 | 1295 | 12 | 1 | 31 |
| earth cross | 300 | 24 | 4 | 1360 | 1450 | 15 | 2 | 59 |
| earth cross | 450 | 20 | 5 | 1700 | 1487.5 | 13 | 3 | 76.5 |
| skai cross | 180 | 24 | 4 | 1050 | 1310 | 13 | 2 | 44 |
| skai cross | 300 | 24 | 7 | 2100 | 1825 | 30.5 | 3 | 68.5 |
| skai cross | 450 | 20 | 12 | 3600 | 2142.5 | 65 | 5 | 100.5 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 13 of 54 items below 0.100: earth/earth.siege_beast 0.042, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, earth/splash 0.042, earth/wall 0.000, skai/wall 0.000, earth/gate 0.000, skai/gate 0.000, earth/hq_last_stand 0.000, skai/hq_last_stand 0.000, earth/cycle_pick 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@600s common=40 rare=250, skai@300s common=540 rare=175, skai@600s common=1935 rare=445
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
