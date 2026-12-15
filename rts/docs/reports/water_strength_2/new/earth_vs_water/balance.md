<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 6428197350846, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 10f15e2908c29393; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | water |
| --- | --- | --- |
| earth | seat - | 34/72 [36.1, 58.6] (distinct 72) |
| water | 38/72 [41.4, 63.9] (distinct 72) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_siege | earth_standard |
| --- | --- | --- |
| earth_siege | - | - |
| earth_standard | - | - |

### earth (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| earth_siege | 3/8 [13.7, 69.4] (distinct 8) | 0/5 [0.0, 43.4] (distinct 5) | 1/5 [3.6, 62.4] (distinct 5) | 0/7 [0.0, 35.4] (distinct 7) |
| earth_standard | 10/12 [55.2, 95.3] (distinct 12) | 4/9 [18.9, 73.3] (distinct 9) | 7/10 [39.7, 89.2] (distinct 10) | 9/16 [33.2, 76.9] (distinct 16) |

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
| earth | earth_siege | 25 | 0.347 | 0 | 0 | 0 | 25 | 4 |
| earth | earth_standard | 47 | 0.653 | 0 | 0 | 0 | 47 | 30 |
| water | water_fast_expand | 20 | 0.278 | 0 | 0 | 0 | 20 | 7 |
| water | water_grasper_pressure | 14 | 0.194 | 0 | 0 | 0 | 14 | 10 |
| water | water_leviathan_tech | 15 | 0.208 | 0 | 0 | 0 | 15 | 7 |
| water | water_standard | 23 | 0.319 | 0 | 0 | 0 | 23 | 14 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 72 | 72 | 1.000 |
| earth | earth.column_cluster | 72 | 72 | 1.000 |
| earth | earth.forge_ring | 72 | 72 | 1.000 |
| earth | earth.gravity_spire | 72 | 72 | 1.000 |
| earth | earth.guardian | 71 | 72 | 0.986 |
| earth | earth.lancer | 72 | 72 | 1.000 |
| earth | earth.quarry_hub | 72 | 72 | 1.000 |
| earth | earth.resonance_vault | 72 | 72 | 1.000 |
| earth | earth.sentinel | 72 | 72 | 1.000 |
| earth | earth.shaping_structure | 0 | 72 | 0.000 |
| earth | earth.siege_beast | 19 | 72 | 0.264 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 72 | 72 | 1.000 |
| earth | earth.siege_beast_plans | 25 | 72 | 0.347 |
| water | water.coral_gate | 0 | 72 | 0.000 |
| water | water.coral_turret | 72 | 72 | 1.000 |
| water | water.coral_wall | 0 | 72 | 0.000 |
| water | water.grasper | 72 | 72 | 1.000 |
| water | water.ink_lobber | 0 | 72 | 0.000 |
| water | water.leviathan | 68 | 72 | 0.944 |
| water | water.pearl_depot | 72 | 72 | 1.000 |
| water | water.reef_runner | 72 | 72 | 1.000 |
| water | water.reef_workshop | 72 | 72 | 1.000 |
| water | water.shell_forge | 72 | 72 | 1.000 |
| water | water.shellback | 72 | 72 | 1.000 |
| water | water.spoutling | 72 | 72 | 1.000 |
| water | water.tidecaller | 0 | 72 | 0.000 |
| water | water.tidepool | 72 | 72 | 1.000 |
| water | water.ink_lobber_plans | 16 | 72 | 0.222 |
| water | water.leviathan_plans | 72 | 72 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| water | wave | 0 | 72 | 0.000 |
| water | drench | 0 | 72 | 0.000 |
| earth | splash | 16 | 72 | 0.222 |
| water | splash | 65 | 72 | 0.903 |
| earth | shield_dome | 70 | 72 | 0.972 |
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
| water | hq_move | 71 | 72 | 0.986 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| water | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| water | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 42 | 72 | 0.583 |
| water | cycle_pick | 45 | 72 | 0.625 |
| earth | raise_ground | 68 | 72 | 0.944 |
| earth | recast | 0 | 72 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 72 | 485 | 175 |
| earth | 600 | 36 | 50 | 145 |
| earth | 900 | 1 | 25 | 370 |
| water | 300 | 72 | 480 | 215 |
| water | 600 | 36 | 70 | 245 |
| water | 900 | 1 | 120 | 455 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 15.5 | 2 | 83.5 | 10 | 278 | 487.5 | 1860 |
| water cross | 72 | 12 | 2 | 65 | 1 | 295.5 | 487.5 | 1722.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 61 | 348 | 3 | 1 |
| water cross | 72 | 58 | 399.5 | 3 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1295 | 12 | 1 | 31 |
| earth cross | 300 | 72 | 5 | 1700 | 1860 | 28 | 2 | 53 |
| earth cross | 450 | 72 | 7 | 2380 | 2007.5 | 46.5 | 3 | 75.5 |
| water cross | 180 | 72 | 4 | 1524 | 1280 | 10 | 2.5 | 67 |
| water cross | 300 | 72 | 7 | 2523 | 1722.5 | 32.5 | 4 | 88 |
| water cross | 450 | 72 | 12 | 4188 | 1960 | 48.5 | 5 | 121 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 17 of 59 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.ink_lobber 0.000, water/water.tidecaller 0.000, water/wave 0.000, water/drench 0.000, water/anti_air_on_water 0.000, earth/wall 0.000, water/wall 0.000, earth/gate 0.000, water/gate 0.000, earth/hq_last_stand 0.000, water/hq_last_stand 0.000, earth/recast 0.000
    CHECK balance_predictor FAIL accuracy=0.708 correct=543 decided=767 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=485 rare=175, earth@900s common=25 rare=370, water@300s common=480 rare=215, water@600s common=70 rare=245, water@900s common=120 rare=455
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
