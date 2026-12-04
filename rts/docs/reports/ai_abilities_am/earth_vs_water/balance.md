<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 20261207, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest aa736c526c85b0f0; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | water |
| --- | --- | --- |
| earth | seat - | 38/72 [41.4, 63.9] (distinct 72) |
| water | 34/72 [36.1, 58.6] (distinct 72) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_guardian_line | earth_siege | earth_standard |
| --- | --- | --- | --- |
| earth_guardian_line | - | - | - |
| earth_siege | - | - | - |
| earth_standard | - | - | - |

### earth (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| earth_guardian_line | 2/3 [20.8, 93.9] (distinct 3) | 0/5 [0.0, 43.4] (distinct 5) | 5/7 [35.9, 91.8] (distinct 7) | 2/7 [8.2, 64.1] (distinct 7) |
| earth_siege | 0/1 [0.0, 79.3] (distinct 1) | 1/5 [3.6, 62.4] (distinct 5) | 6/7 [48.7, 97.4] (distinct 7) | 1/6 [3.0, 56.4] (distinct 6) |
| earth_standard | 6/7 [48.7, 97.4] (distinct 7) | 1/6 [3.0, 56.4] (distinct 6) | 7/8 [52.9, 97.8] (distinct 8) | 7/10 [39.7, 89.2] (distinct 10) |

### water (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| water_fast_expand | - | - | - | - |
| water_grasper_pressure | - | - | - | - |
| water_leviathan_tech | - | - | - | - |
| water_standard | - | - | - | - |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth | earth_guardian_line | 22 | 0.306 | 0 | 0 | 0 | 22 | 9 |
| earth | earth_siege | 19 | 0.264 | 0 | 0 | 0 | 19 | 8 |
| earth | earth_standard | 31 | 0.431 | 0 | 0 | 0 | 31 | 21 |
| water | water_fast_expand | 11 | 0.153 | 0 | 0 | 0 | 11 | 3 |
| water | water_grasper_pressure | 16 | 0.222 | 0 | 0 | 0 | 16 | 14 |
| water | water_leviathan_tech | 22 | 0.306 | 0 | 0 | 0 | 22 | 4 |
| water | water_standard | 23 | 0.319 | 0 | 0 | 0 | 23 | 13 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 72 | 72 | 1.000 |
| earth | earth.column_cluster | 72 | 72 | 1.000 |
| earth | earth.forge_ring | 72 | 72 | 1.000 |
| earth | earth.gravity_spire | 72 | 72 | 1.000 |
| earth | earth.guardian | 72 | 72 | 1.000 |
| earth | earth.lancer | 72 | 72 | 1.000 |
| earth | earth.quarry_hub | 72 | 72 | 1.000 |
| earth | earth.resonance_vault | 72 | 72 | 1.000 |
| earth | earth.sentinel | 72 | 72 | 1.000 |
| earth | earth.shaping_structure | 0 | 72 | 0.000 |
| earth | earth.siege_beast | 15 | 72 | 0.208 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 72 | 72 | 1.000 |
| earth | earth.siege_beast_plans | 22 | 72 | 0.306 |
| water | water.coral_gate | 0 | 72 | 0.000 |
| water | water.coral_turret | 72 | 72 | 1.000 |
| water | water.coral_wall | 0 | 72 | 0.000 |
| water | water.grasper | 72 | 72 | 1.000 |
| water | water.ink_lobber | 39 | 72 | 0.542 |
| water | water.leviathan | 54 | 72 | 0.750 |
| water | water.pearl_depot | 72 | 72 | 1.000 |
| water | water.reef_runner | 72 | 72 | 1.000 |
| water | water.reef_workshop | 72 | 72 | 1.000 |
| water | water.shell_forge | 72 | 72 | 1.000 |
| water | water.shellback | 72 | 72 | 1.000 |
| water | water.spoutling | 72 | 72 | 1.000 |
| water | water.tidecaller | 0 | 72 | 0.000 |
| water | water.tidepool | 72 | 72 | 1.000 |
| water | water.ink_lobber_plans | 72 | 72 | 1.000 |
| water | water.leviathan_plans | 72 | 72 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| water | wave | 0 | 72 | 0.000 |
| water | drench | 0 | 72 | 0.000 |
| earth | splash | 12 | 72 | 0.167 |
| water | splash | 56 | 72 | 0.778 |
| earth | shield_dome | 72 | 72 | 1.000 |
| water | shield_dome | 72 | 72 | 1.000 |
| water | anti_air_on_water | 0 | 72 | 0.000 |
| water | flood_source | 72 | 72 | 1.000 |
| earth | wall | 0 | 72 | 0.000 |
| water | wall | 0 | 72 | 0.000 |
| earth | gate | 0 | 72 | 0.000 |
| water | gate | 0 | 72 | 0.000 |
| earth | static_defence | 72 | 72 | 1.000 |
| water | static_defence | 72 | 72 | 1.000 |
| earth | expansion | 72 | 72 | 1.000 |
| water | expansion | 72 | 72 | 1.000 |
| earth | rare | 72 | 72 | 1.000 |
| water | rare | 72 | 72 | 1.000 |
| earth | hq_move | 58 | 72 | 0.806 |
| water | hq_move | 67 | 72 | 0.931 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| water | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| water | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 37 | 72 | 0.514 |
| water | cycle_pick | 53 | 72 | 0.736 |
| earth | raise_ground | 72 | 72 | 1.000 |
| earth | recast | 0 | 72 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 72 | 405 | 215 |
| earth | 600 | 32 | 60 | 190 |
| earth | 900 | 4 | 40 | 235 |
| water | 300 | 72 | 575 | 165 |
| water | 600 | 32 | 60 | 385 |
| water | 900 | 4 | 35 | 835 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 14.5 | 3 | 85.5 | 8 | 321.5 | 410 | 1782.5 |
| water cross | 72 | 12 | 2 | 74 | 2.5 | 281.5 | 575 | 1730 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 59 | 383 | 5 | 1 |
| water cross | 72 | 52 | 442 | 4 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1340 | 12 | 1 | 30 |
| earth cross | 300 | 72 | 4 | 1360 | 1782.5 | 28 | 2 | 47 |
| earth cross | 450 | 72 | 7 | 2380 | 2060 | 50.5 | 3 | 70.5 |
| water cross | 180 | 72 | 4 | 1524 | 1277.5 | 13 | 2 | 66 |
| water cross | 300 | 72 | 7 | 2523 | 1730 | 35 | 4 | 87 |
| water cross | 450 | 72 | 12 | 4188 | 2067.5 | 50.5 | 5 | 119 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 16 of 59 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.tidecaller 0.000, water/wave 0.000, water/drench 0.000, water/anti_air_on_water 0.000, earth/wall 0.000, water/wall 0.000, earth/gate 0.000, water/gate 0.000, earth/hq_last_stand 0.000, water/hq_last_stand 0.000, earth/recast 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=405 rare=215, earth@600s common=60 rare=190, earth@900s common=40 rare=235, water@300s common=575 rare=165, water@600s common=60 rare=385, water@900s common=35 rare=835
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
