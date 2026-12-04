<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 7701042219, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 194e5eb8e8564b47; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | skai | water |
| --- | --- | --- |
| skai | seat - | 68/72 [86.6, 97.8] (distinct 72) |
| water | 4/72 [2.2, 13.4] (distinct 72) | seat - |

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
| skai_air | 5/6 [43.6, 97.0] (distinct 6) | 4/4 [51.0, 100.0] (distinct 4) | 3/4 [30.1, 95.4] (distinct 4) | 6/6 [61.0, 100.0] (distinct 6) |
| skai_fast_expand | 2/2 [34.2, 100.0] (distinct 2) | 3/3 [43.8, 100.0] (distinct 3) | 5/5 [56.6, 100.0] (distinct 5) | 8/8 [67.6, 100.0] (distinct 8) |
| skai_standard | 5/6 [43.6, 97.0] (distinct 6) | 3/3 [43.8, 100.0] (distinct 3) | 3/3 [43.8, 100.0] (distinct 3) | 4/4 [51.0, 100.0] (distinct 4) |
| skai_windrunner_pressure | 2/2 [34.2, 100.0] (distinct 2) | 7/7 [64.6, 100.0] (distinct 7) | 3/4 [30.1, 95.4] (distinct 4) | 5/5 [56.6, 100.0] (distinct 5) |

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
| skai | skai_air | 20 | 0.278 | 0 | 0 | 0 | 20 | 18 |
| skai | skai_fast_expand | 18 | 0.250 | 0 | 0 | 0 | 18 | 18 |
| skai | skai_standard | 16 | 0.222 | 0 | 0 | 0 | 16 | 15 |
| skai | skai_windrunner_pressure | 18 | 0.250 | 0 | 0 | 0 | 18 | 17 |
| water | water_fast_expand | 16 | 0.222 | 0 | 0 | 0 | 16 | 2 |
| water | water_grasper_pressure | 17 | 0.236 | 0 | 0 | 0 | 17 | 0 |
| water | water_leviathan_tech | 16 | 0.222 | 0 | 0 | 0 | 16 | 2 |
| water | water_standard | 23 | 0.319 | 0 | 0 | 0 | 23 | 0 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| skai | skai.perch_depot | 72 | 72 | 1.000 |
| skai | skai.perch_tower | 72 | 72 | 1.000 |
| skai | skai.roc_rider | 72 | 72 | 1.000 |
| skai | skai.roost | 72 | 72 | 1.000 |
| skai | skai.storm_spire | 72 | 72 | 1.000 |
| skai | skai.stormcaller | 25 | 72 | 0.347 |
| skai | skai.talon_archer | 72 | 72 | 1.000 |
| skai | skai.thunderhead | 57 | 72 | 0.792 |
| skai | skai.wind_baffle | 0 | 72 | 0.000 |
| skai | skai.wind_gate | 0 | 72 | 0.000 |
| skai | skai.windrunner | 72 | 72 | 1.000 |
| skai | skai.windspire | 72 | 72 | 1.000 |
| skai | skai.stormcaller_plans | 72 | 72 | 1.000 |
| skai | skai.thunderhead_plans | 70 | 72 | 0.972 |
| water | water.coral_gate | 0 | 72 | 0.000 |
| water | water.coral_turret | 72 | 72 | 1.000 |
| water | water.coral_wall | 0 | 72 | 0.000 |
| water | water.grasper | 67 | 72 | 0.931 |
| water | water.ink_lobber | 43 | 72 | 0.597 |
| water | water.leviathan | 70 | 72 | 0.972 |
| water | water.pearl_depot | 72 | 72 | 1.000 |
| water | water.reef_runner | 72 | 72 | 1.000 |
| water | water.reef_workshop | 72 | 72 | 1.000 |
| water | water.shell_forge | 72 | 72 | 1.000 |
| water | water.shellback | 72 | 72 | 1.000 |
| water | water.spoutling | 72 | 72 | 1.000 |
| water | water.tidecaller | 0 | 72 | 0.000 |
| water | water.tidepool | 72 | 72 | 1.000 |
| water | water.ink_lobber_plans | 71 | 72 | 0.986 |
| water | water.leviathan_plans | 71 | 72 | 0.986 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| water | wave | 0 | 72 | 0.000 |
| water | drench | 70 | 72 | 0.972 |
| skai | splash | 55 | 72 | 0.764 |
| water | splash | 71 | 72 | 0.986 |
| water | shield_dome | 72 | 72 | 1.000 |
| skai | momentum | 72 | 72 | 1.000 |
| water | anti_air_on_water | 59 | 72 | 0.819 |
| water | flood_source | 72 | 72 | 1.000 |
| skai | wall | 0 | 72 | 0.000 |
| water | wall | 0 | 72 | 0.000 |
| skai | gate | 0 | 72 | 0.000 |
| water | gate | 0 | 72 | 0.000 |
| skai | static_defence | 72 | 72 | 1.000 |
| water | static_defence | 72 | 72 | 1.000 |
| skai | expansion | 72 | 72 | 1.000 |
| water | expansion | 72 | 72 | 1.000 |
| skai | rare | 72 | 72 | 1.000 |
| water | rare | 72 | 72 | 1.000 |
| skai | hq_move | 72 | 72 | 1.000 |
| water | hq_move | 44 | 72 | 0.611 |
| skai | hq_last_stand | 0 | 72 | 0.000 |
| water | hq_last_stand | 0 | 72 | 0.000 |
| skai | core_capture | 72 | 72 | 1.000 |
| water | core_capture | 72 | 72 | 1.000 |
| skai | cycle_pick | 26 | 72 | 0.361 |
| water | cycle_pick | 19 | 72 | 0.264 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| skai | 300 | 72 | 605 | 200 |
| skai | 600 | 36 | 90 | 310 |
| skai | 900 | 4 | 10 | 70 |
| water | 300 | 72 | 80 | 165 |
| water | 600 | 36 | 45 | 245 |
| water | 900 | 4 | 40 | 320 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai cross | 72 | 3 | 0 | 28.5 | 6 | 552 | 605 | 1925 |
| water cross | 72 | 31 | 9.5 | 106.5 | 5 | 119.5 | 80 | 1715 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| skai cross | 72 | 10 | 438.5 | 3 | 0 |
| water cross | 72 | 70 | 338 | 4 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai cross | 180 | 72 | 4 | 1050 | 1365 | 12 | 2 | 42 |
| skai cross | 300 | 72 | 7 | 2100 | 1925 | 32 | 3 | 65 |
| skai cross | 450 | 72 | 12 | 3600 | 2165 | 60 | 5 | 98.5 |
| water cross | 180 | 72 | 4 | 1524 | 1352.5 | 12 | 2 | 66 |
| water cross | 300 | 72 | 6 | 2190 | 1715 | 21.5 | 3 | 81.5 |
| water cross | 450 | 72 | 8 | 2856 | 1657.5 | 14 | 4 | 102.5 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 12 of 56 items below 0.100: skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.tidecaller 0.000, water/wave 0.000, skai/wall 0.000, water/wall 0.000, skai/gate 0.000, water/gate 0.000, skai/hq_last_stand 0.000, water/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: skai@300s common=605 rare=200, skai@600s common=90 rare=310, water@300s common=80 rare=165, water@600s common=45 rare=245, water@900s common=40 rare=320
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
