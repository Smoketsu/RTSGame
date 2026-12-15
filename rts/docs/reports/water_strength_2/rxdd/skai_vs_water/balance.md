<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5_rxdd

- Profile aggressive_s5_rxdd plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 10f15e2908c29393; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | skai | water |
| --- | --- | --- |
| skai | seat - | 19/24 [59.5, 90.8] (distinct 24) |
| water | 5/24 [9.2, 40.5] (distinct 24) | seat - |

## Opening matrix

### skai (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| skai_air | - | - | - | - |
| skai_fast_expand | - | - | - | - |
| skai_standard | - | - | - | - |
| skai_windrunner_pressure | - | - | - | - |

### skai (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| skai_air | 3/3 [43.8, 100.0] (distinct 3) | 0/2 [0.0, 65.8] (distinct 2) | 3/3 [43.8, 100.0] (distinct 3) | 2/2 [34.2, 100.0] (distinct 2) |
| skai_fast_expand | - | - | 1/1 [20.7, 100.0] (distinct 1) | 2/3 [20.8, 93.9] (distinct 3) |
| skai_standard | 0/1 [0.0, 79.3] (distinct 1) | 1/1 [20.7, 100.0] (distinct 1) | 2/2 [34.2, 100.0] (distinct 2) | 3/3 [43.8, 100.0] (distinct 3) |
| skai_windrunner_pressure | 2/2 [34.2, 100.0] (distinct 2) | - | - | 0/1 [0.0, 79.3] (distinct 1) |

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
| skai | skai_air | 10 | 0.417 | 0 | 0 | 0 | 10 | 8 |
| skai | skai_fast_expand | 4 | 0.167 | 0 | 0 | 0 | 4 | 3 |
| skai | skai_standard | 7 | 0.292 | 0 | 0 | 0 | 7 | 6 |
| skai | skai_windrunner_pressure | 3 | 0.125 | 0 | 0 | 0 | 3 | 2 |
| water | water_fast_expand | 6 | 0.250 | 0 | 0 | 0 | 6 | 1 |
| water | water_grasper_pressure | 3 | 0.125 | 0 | 0 | 0 | 3 | 2 |
| water | water_leviathan_tech | 6 | 0.250 | 0 | 0 | 0 | 6 | 0 |
| water | water_standard | 9 | 0.375 | 0 | 0 | 0 | 9 | 2 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| skai | skai.perch_depot | 24 | 24 | 1.000 |
| skai | skai.perch_tower | 24 | 24 | 1.000 |
| skai | skai.roc_rider | 24 | 24 | 1.000 |
| skai | skai.roost | 24 | 24 | 1.000 |
| skai | skai.storm_spire | 24 | 24 | 1.000 |
| skai | skai.stormcaller | 5 | 24 | 0.208 |
| skai | skai.talon_archer | 24 | 24 | 1.000 |
| skai | skai.thunderhead | 21 | 24 | 0.875 |
| skai | skai.wind_baffle | 0 | 24 | 0.000 |
| skai | skai.wind_gate | 0 | 24 | 0.000 |
| skai | skai.windrunner | 24 | 24 | 1.000 |
| skai | skai.windspire | 24 | 24 | 1.000 |
| skai | skai.stormcaller_plans | 23 | 24 | 0.958 |
| skai | skai.thunderhead_plans | 23 | 24 | 0.958 |
| water | water.coral_gate | 0 | 24 | 0.000 |
| water | water.coral_turret | 24 | 24 | 1.000 |
| water | water.coral_wall | 0 | 24 | 0.000 |
| water | water.grasper | 24 | 24 | 1.000 |
| water | water.ink_lobber | 0 | 24 | 0.000 |
| water | water.leviathan | 24 | 24 | 1.000 |
| water | water.pearl_depot | 24 | 24 | 1.000 |
| water | water.reef_runner | 24 | 24 | 1.000 |
| water | water.reef_workshop | 24 | 24 | 1.000 |
| water | water.shell_forge | 24 | 24 | 1.000 |
| water | water.shellback | 24 | 24 | 1.000 |
| water | water.spoutling | 24 | 24 | 1.000 |
| water | water.tidecaller | 0 | 24 | 0.000 |
| water | water.tidepool | 24 | 24 | 1.000 |
| water | water.ink_lobber_plans | 0 | 24 | 0.000 |
| water | water.leviathan_plans | 24 | 24 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| water | wave | 0 | 24 | 0.000 |
| water | drench | 24 | 24 | 1.000 |
| skai | splash | 22 | 24 | 0.917 |
| water | splash | 24 | 24 | 1.000 |
| water | shield_dome | 24 | 24 | 1.000 |
| skai | momentum | 24 | 24 | 1.000 |
| water | anti_air_on_water | 17 | 24 | 0.708 |
| water | flood_source | 24 | 24 | 1.000 |
| skai | wall | 0 | 24 | 0.000 |
| water | wall | 0 | 24 | 0.000 |
| skai | gate | 0 | 24 | 0.000 |
| water | gate | 0 | 24 | 0.000 |
| skai | static_defence | 24 | 24 | 1.000 |
| water | static_defence | 24 | 24 | 1.000 |
| skai | expansion | 24 | 24 | 1.000 |
| water | expansion | 24 | 24 | 1.000 |
| skai | rare | 24 | 24 | 1.000 |
| water | rare | 24 | 24 | 1.000 |
| skai | hq_move | 24 | 24 | 1.000 |
| water | hq_move | 18 | 24 | 0.750 |
| skai | hq_last_stand | 0 | 24 | 0.000 |
| water | hq_last_stand | 0 | 24 | 0.000 |
| skai | core_capture | 24 | 24 | 1.000 |
| water | core_capture | 24 | 24 | 1.000 |
| skai | cycle_pick | 8 | 24 | 0.333 |
| water | cycle_pick | 7 | 24 | 0.292 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| skai | 300 | 24 | 580 | 205 |
| skai | 600 | 12 | 90 | 265 |
| skai | 900 | 0 | - | - |
| water | 300 | 24 | 115 | 140 |
| water | 600 | 12 | 50 | 260 |
| water | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai cross | 24 | 4 | 0 | 56.5 | 8 | 557 | 620 | 1767.5 |
| water cross | 24 | 17 | 1 | 94.5 | 7 | 174.5 | 115 | 1630 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| skai cross | 24 | 10 | 422.5 | 1 | 0 |
| water cross | 24 | 24 | 347 | 3.5 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai cross | 180 | 24 | 3 | 900 | 1310 | 11 | 2 | 40 |
| skai cross | 300 | 24 | 7 | 2100 | 1767.5 | 29.5 | 3 | 71 |
| skai cross | 450 | 24 | 12 | 3600 | 2107.5 | 55.5 | 5 | 97 |
| water cross | 180 | 24 | 3.5 | 1357.5 | 1345 | 9 | 2 | 61 |
| water cross | 300 | 24 | 7 | 2523 | 1630 | 25 | 4 | 86 |
| water cross | 450 | 24 | 9 | 3189 | 1702.5 | 22 | 5 | 113 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 14 of 56 items below 0.100: skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.ink_lobber 0.000, water/water.tidecaller 0.000, water/water.ink_lobber_plans 0.000, water/wave 0.000, skai/wall 0.000, water/wall 0.000, skai/gate 0.000, water/gate 0.000, skai/hq_last_stand 0.000, water/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.708 correct=543 decided=767 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: skai@300s common=580 rare=205, skai@600s common=90 rare=265, water@600s common=50 rare=260
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
