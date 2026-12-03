<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 20261207, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest aa736c526c85b0f0; 72 games, 71 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | skai |
| --- | --- | --- |
| earth | seat - | 0/72 [0.0, 5.1] (distinct 71) |
| skai | 72/72 [94.9, 100.0] (distinct 71) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_guardian_line | earth_siege | earth_standard |
| --- | --- | --- | --- |
| earth_guardian_line | - | - | - |
| earth_siege | - | - | - |
| earth_standard | - | - | - |

### earth (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| earth_guardian_line | 0/8 [0.0, 32.4] (distinct 8) | 0/6 [0.0, 39.0] (distinct 6) | 0/4 [0.0, 49.0] (distinct 4) | 0/3 [0.0, 56.2] (distinct 3) |
| earth_siege | 0/7 [0.0, 35.4] (distinct 7) | 0/5 [0.0, 43.4] (distinct 5) | 0/3 [0.0, 56.2] (distinct 3) | 0/7 [0.0, 35.4] (distinct 7) |
| earth_standard | 0/5 [0.0, 43.4] (distinct 5) | 0/9 [0.0, 32.4] (distinct 8) | 0/8 [0.0, 32.4] (distinct 8) | 0/7 [0.0, 35.4] (distinct 7) |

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
| earth | earth_guardian_line | 21 | 0.292 | 0 | 0 | 0 | 21 | 0 |
| earth | earth_siege | 22 | 0.306 | 0 | 0 | 0 | 22 | 0 |
| earth | earth_standard | 29 | 0.403 | 0 | 0 | 0 | 29 | 0 |
| skai | skai_air | 20 | 0.278 | 0 | 0 | 0 | 20 | 20 |
| skai | skai_fast_expand | 20 | 0.278 | 0 | 0 | 0 | 20 | 20 |
| skai | skai_standard | 15 | 0.208 | 0 | 0 | 0 | 15 | 15 |
| skai | skai_windrunner_pressure | 17 | 0.236 | 0 | 0 | 0 | 17 | 17 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 72 | 72 | 1.000 |
| earth | earth.column_cluster | 72 | 72 | 1.000 |
| earth | earth.forge_ring | 72 | 72 | 1.000 |
| earth | earth.gravity_spire | 72 | 72 | 1.000 |
| earth | earth.guardian | 50 | 72 | 0.694 |
| earth | earth.lancer | 61 | 72 | 0.847 |
| earth | earth.quarry_hub | 72 | 72 | 1.000 |
| earth | earth.resonance_vault | 70 | 72 | 0.972 |
| earth | earth.sentinel | 72 | 72 | 1.000 |
| earth | earth.shaping_structure | 70 | 72 | 0.972 |
| earth | earth.siege_beast | 9 | 72 | 0.125 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 63 | 72 | 0.875 |
| earth | earth.siege_beast_plans | 16 | 72 | 0.222 |
| skai | skai.perch_depot | 72 | 72 | 1.000 |
| skai | skai.perch_tower | 72 | 72 | 1.000 |
| skai | skai.roc_rider | 72 | 72 | 1.000 |
| skai | skai.roost | 72 | 72 | 1.000 |
| skai | skai.storm_spire | 72 | 72 | 1.000 |
| skai | skai.stormcaller | 22 | 72 | 0.306 |
| skai | skai.talon_archer | 72 | 72 | 1.000 |
| skai | skai.thunderhead | 54 | 72 | 0.750 |
| skai | skai.wind_baffle | 0 | 72 | 0.000 |
| skai | skai.wind_gate | 0 | 72 | 0.000 |
| skai | skai.windrunner | 72 | 72 | 1.000 |
| skai | skai.windspire | 72 | 72 | 1.000 |
| skai | skai.stormcaller_plans | 67 | 72 | 0.931 |
| skai | skai.thunderhead_plans | 72 | 72 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | downdraft | 67 | 72 | 0.931 |
| earth | splash | 9 | 72 | 0.125 |
| skai | splash | 45 | 72 | 0.625 |
| earth | shield_dome | 50 | 72 | 0.694 |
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
| earth | hq_move | 13 | 72 | 0.181 |
| skai | hq_move | 72 | 72 | 1.000 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| skai | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| skai | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 4 | 72 | 0.056 |
| skai | cycle_pick | 52 | 72 | 0.722 |
| earth | raise_ground | 50 | 72 | 0.694 |
| earth | recast | 47 | 72 | 0.653 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 72 | 295 | 150 |
| earth | 600 | 12 | 35 | 277 |
| earth | 900 | 0 | - | - |
| skai | 300 | 72 | 610 | 195 |
| skai | 600 | 12 | 1765 | 405 |
| skai | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 26.5 | 10.5 | 121.5 | 6.5 | 235.5 | 300 | 1635 |
| skai cross | 72 | 1 | 1 | 8 | 0 | 760.5 | 612.5 | 1775 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 72 | 329.5 | 6 | 3 |
| skai cross | 72 | 1 | 443 | 1 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1310 | 10 | 1 | 31 |
| earth cross | 300 | 72 | 4 | 1360 | 1635 | 12 | 2 | 45.5 |
| earth cross | 450 | 57 | 6 | 2040 | 1580 | 17 | 3 | 72 |
| skai cross | 180 | 72 | 3 | 800 | 1305 | 13 | 2 | 39 |
| skai cross | 300 | 72 | 7 | 2100 | 1775 | 33 | 3 | 70 |
| skai cross | 450 | 57 | 12 | 3600 | 2160 | 64 | 5 | 98 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 11 of 54 items below 0.100: earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, earth/wall 0.000, skai/wall 0.000, earth/gate 0.000, skai/gate 0.000, earth/hq_last_stand 0.000, skai/hq_last_stand 0.000, earth/cycle_pick 0.056
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@600s common=35 rare=277, skai@300s common=610 rare=195, skai@600s common=1765 rare=405
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
