<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5_rxdd

- Profile aggressive_s5_rxdd plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 10f15e2908c29393; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | water |
| --- | --- | --- |
| earth | seat - | 6/24 [12.0, 44.9] (distinct 24) |
| water | 18/24 [55.1, 88.0] (distinct 24) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_siege | earth_standard |
| --- | --- | --- |
| earth_siege | - | - |
| earth_standard | - | - |

### earth (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| earth_siege | 1/4 [4.6, 69.9] (distinct 4) | - | 0/2 [0.0, 65.8] (distinct 2) | - |
| earth_standard | 2/5 [11.8, 76.9] (distinct 5) | 0/3 [0.0, 56.2] (distinct 3) | 2/3 [20.8, 93.9] (distinct 3) | 1/7 [2.6, 51.3] (distinct 7) |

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
| earth | earth_siege | 6 | 0.250 | 0 | 0 | 0 | 6 | 1 |
| earth | earth_standard | 18 | 0.750 | 0 | 0 | 0 | 18 | 5 |
| water | water_fast_expand | 9 | 0.375 | 0 | 0 | 0 | 9 | 6 |
| water | water_grasper_pressure | 3 | 0.125 | 0 | 0 | 0 | 3 | 3 |
| water | water_leviathan_tech | 5 | 0.208 | 0 | 0 | 0 | 5 | 3 |
| water | water_standard | 7 | 0.292 | 0 | 0 | 0 | 7 | 6 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 24 | 24 | 1.000 |
| earth | earth.column_cluster | 24 | 24 | 1.000 |
| earth | earth.forge_ring | 24 | 24 | 1.000 |
| earth | earth.gravity_spire | 24 | 24 | 1.000 |
| earth | earth.guardian | 22 | 24 | 0.917 |
| earth | earth.lancer | 24 | 24 | 1.000 |
| earth | earth.quarry_hub | 24 | 24 | 1.000 |
| earth | earth.resonance_vault | 23 | 24 | 0.958 |
| earth | earth.sentinel | 24 | 24 | 1.000 |
| earth | earth.shaping_structure | 0 | 24 | 0.000 |
| earth | earth.siege_beast | 3 | 24 | 0.125 |
| earth | earth.stone_gate | 0 | 24 | 0.000 |
| earth | earth.stone_wall | 0 | 24 | 0.000 |
| earth | earth.guardian_plans | 23 | 24 | 0.958 |
| earth | earth.siege_beast_plans | 6 | 24 | 0.250 |
| water | water.coral_gate | 0 | 24 | 0.000 |
| water | water.coral_turret | 24 | 24 | 1.000 |
| water | water.coral_wall | 0 | 24 | 0.000 |
| water | water.grasper | 24 | 24 | 1.000 |
| water | water.ink_lobber | 0 | 24 | 0.000 |
| water | water.leviathan | 23 | 24 | 0.958 |
| water | water.pearl_depot | 24 | 24 | 1.000 |
| water | water.reef_runner | 24 | 24 | 1.000 |
| water | water.reef_workshop | 24 | 24 | 1.000 |
| water | water.shell_forge | 24 | 24 | 1.000 |
| water | water.shellback | 24 | 24 | 1.000 |
| water | water.spoutling | 24 | 24 | 1.000 |
| water | water.tidecaller | 0 | 24 | 0.000 |
| water | water.tidepool | 24 | 24 | 1.000 |
| water | water.ink_lobber_plans | 5 | 24 | 0.208 |
| water | water.leviathan_plans | 24 | 24 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| water | wave | 0 | 24 | 0.000 |
| water | drench | 0 | 24 | 0.000 |
| earth | splash | 2 | 24 | 0.083 |
| water | splash | 21 | 24 | 0.875 |
| earth | shield_dome | 22 | 24 | 0.917 |
| water | shield_dome | 24 | 24 | 1.000 |
| water | anti_air_on_water | 0 | 24 | 0.000 |
| water | flood_source | 24 | 24 | 1.000 |
| earth | wall | 0 | 24 | 0.000 |
| water | wall | 0 | 24 | 0.000 |
| earth | gate | 0 | 24 | 0.000 |
| water | gate | 0 | 24 | 0.000 |
| earth | static_defence | 24 | 24 | 1.000 |
| water | static_defence | 24 | 24 | 1.000 |
| earth | expansion | 24 | 24 | 1.000 |
| water | expansion | 24 | 24 | 1.000 |
| earth | rare | 24 | 24 | 1.000 |
| water | rare | 24 | 24 | 1.000 |
| earth | hq_move | 19 | 24 | 0.792 |
| water | hq_move | 24 | 24 | 1.000 |
| earth | hq_last_stand | 0 | 24 | 0.000 |
| water | hq_last_stand | 0 | 24 | 0.000 |
| earth | core_capture | 24 | 24 | 1.000 |
| water | core_capture | 24 | 24 | 1.000 |
| earth | cycle_pick | 11 | 24 | 0.458 |
| water | cycle_pick | 15 | 24 | 0.625 |
| earth | raise_ground | 21 | 24 | 0.875 |
| earth | recast | 0 | 24 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 24 | 320 | 180 |
| earth | 600 | 14 | 35 | 275 |
| earth | 900 | 2 | 30 | 105 |
| water | 300 | 24 | 560 | 215 |
| water | 600 | 14 | 75 | 385 |
| water | 900 | 2 | 30 | 150 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 24 | 11.5 | 1 | 103.5 | 18.5 | 234.5 | 347.5 | 1735 |
| water cross | 24 | 5.5 | 1 | 117 | 5.5 | 387.5 | 565 | 1722.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 24 | 21 | 341 | 2.5 | 0.5 |
| water cross | 24 | 16 | 419.5 | 2 | 0 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 24 | 2 | 680 | 1112.5 | 12 | 1 | 36 |
| earth cross | 300 | 24 | 4 | 1360 | 1735 | 28 | 2 | 50 |
| earth cross | 450 | 24 | 6.5 | 2210 | 1930 | 41.5 | 3 | 68.5 |
| water cross | 180 | 24 | 3 | 1191 | 1190 | 8 | 2 | 64.5 |
| water cross | 300 | 24 | 7 | 2523 | 1722.5 | 31 | 4 | 87.5 |
| water cross | 450 | 24 | 12 | 4188 | 2002.5 | 50 | 5 | 122 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 18 of 59 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.ink_lobber 0.000, water/water.tidecaller 0.000, water/wave 0.000, water/drench 0.000, earth/splash 0.083, water/anti_air_on_water 0.000, earth/wall 0.000, water/wall 0.000, earth/gate 0.000, water/gate 0.000, earth/hq_last_stand 0.000, water/hq_last_stand 0.000, earth/recast 0.000
    CHECK balance_predictor FAIL accuracy=0.708 correct=543 decided=767 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=320 rare=180, earth@600s common=35 rare=275, water@300s common=560 rare=215, water@600s common=75 rare=385
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
