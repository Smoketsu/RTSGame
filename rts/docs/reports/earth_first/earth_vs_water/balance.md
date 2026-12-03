<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 20261205, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest ae65e90520685ed0; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | water |
| --- | --- | --- |
| earth | seat - | 66/72 [83.0, 96.1] (distinct 72) |
| water | 6/72 [3.9, 17.0] (distinct 72) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_standard |
| --- | --- |
| earth_standard | - |

### earth (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| earth_standard | 11/11 [74.1, 100.0] (distinct 11) | 12/16 [50.5, 89.8] (distinct 16) | 21/22 [78.2, 99.2] (distinct 22) | 22/23 [79.0, 99.2] (distinct 23) |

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
| earth | earth_standard | 72 | 1.000 | 0 | 0 | 0 | 72 | 66 |
| water | water_fast_expand | 11 | 0.153 | 0 | 0 | 0 | 11 | 0 |
| water | water_grasper_pressure | 16 | 0.222 | 0 | 0 | 0 | 16 | 4 |
| water | water_leviathan_tech | 22 | 0.306 | 0 | 0 | 0 | 22 | 1 |
| water | water_standard | 23 | 0.319 | 0 | 0 | 0 | 23 | 1 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 72 | 72 | 1.000 |
| earth | earth.column_cluster | 72 | 72 | 1.000 |
| earth | earth.forge_ring | 72 | 72 | 1.000 |
| earth | earth.gravity_spire | 71 | 72 | 0.986 |
| earth | earth.guardian | 8 | 72 | 0.111 |
| earth | earth.lancer | 72 | 72 | 1.000 |
| earth | earth.quarry_hub | 72 | 72 | 1.000 |
| earth | earth.resonance_vault | 31 | 72 | 0.431 |
| earth | earth.sentinel | 72 | 72 | 1.000 |
| earth | earth.shaping_structure | 0 | 72 | 0.000 |
| earth | earth.siege_beast | 0 | 72 | 0.000 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 17 | 72 | 0.236 |
| earth | earth.siege_beast_plans | 8 | 72 | 0.111 |
| water | water.coral_gate | 0 | 72 | 0.000 |
| water | water.coral_turret | 72 | 72 | 1.000 |
| water | water.coral_wall | 0 | 72 | 0.000 |
| water | water.grasper | 72 | 72 | 1.000 |
| water | water.ink_lobber | 24 | 72 | 0.333 |
| water | water.leviathan | 36 | 72 | 0.500 |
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
| earth | splash | 0 | 72 | 0.000 |
| water | splash | 48 | 72 | 0.667 |
| earth | shield_dome | 3 | 72 | 0.042 |
| water | shield_dome | 72 | 72 | 1.000 |
| water | anti_air_on_water | 0 | 72 | 0.000 |
| water | flood_source | 72 | 72 | 1.000 |
| earth | wall | 0 | 72 | 0.000 |
| water | wall | 0 | 72 | 0.000 |
| earth | gate | 0 | 72 | 0.000 |
| water | gate | 0 | 72 | 0.000 |
| earth | static_defence | 71 | 72 | 0.986 |
| water | static_defence | 72 | 72 | 1.000 |
| earth | expansion | 72 | 72 | 1.000 |
| water | expansion | 72 | 72 | 1.000 |
| earth | rare | 72 | 72 | 1.000 |
| water | rare | 72 | 72 | 1.000 |
| earth | hq_move | 70 | 72 | 0.972 |
| water | hq_move | 59 | 72 | 0.819 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| water | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| water | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 33 | 72 | 0.458 |
| water | cycle_pick | 41 | 72 | 0.569 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 72 | 350 | 200 |
| earth | 600 | 30 | 70 | 330 |
| earth | 900 | 0 | - | - |
| water | 300 | 72 | 520 | 135 |
| water | 600 | 30 | 55 | 285 |
| water | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 9.5 | 2 | 68.5 | 7 | 336.5 | 350 | 1860 |
| water cross | 72 | 21 | 4 | 104 | 7 | 211 | 530 | 1730 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 46 | 400.5 | 5 | 1 |
| water cross | 72 | 70 | 396 | 4 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1342.5 | 12 | 1 | 30 |
| earth cross | 300 | 72 | 5 | 1700 | 1860 | 34 | 2 | 57 |
| earth cross | 450 | 72 | 8 | 2720 | 2192.5 | 62 | 3 | 70 |
| water cross | 180 | 72 | 4 | 1524 | 1262.5 | 13.5 | 3 | 70 |
| water cross | 300 | 72 | 7 | 2523 | 1730 | 34.5 | 4 | 87 |
| water cross | 450 | 72 | 11 | 3855 | 1942.5 | 37 | 5 | 115 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 18 of 57 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.siege_beast 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.tidecaller 0.000, water/wave 0.000, water/drench 0.000, earth/splash 0.000, earth/shield_dome 0.042, water/anti_air_on_water 0.000, earth/wall 0.000, water/wall 0.000, earth/gate 0.000, water/gate 0.000, earth/hq_last_stand 0.000, water/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=350 rare=200, earth@600s common=70 rare=330, water@300s common=520 rare=135, water@600s common=55 rare=285
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
