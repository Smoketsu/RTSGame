<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5_rxdd

- Profile aggressive_s5_rxdd plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 10f15e2908c29393; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | fire | water |
| --- | --- | --- |
| fire | seat - | 9/24 [21.2, 57.3] (distinct 24) |
| water | 15/24 [42.7, 78.8] (distinct 24) | seat - |

## Opening matrix

### fire (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| fire_artillery_tech | - | - | - |
| fire_pressure | - | - | - |
| fire_standard | - | - | - |

### fire (rows) against water (columns)

| | water_fast_expand | water_grasper_pressure | water_leviathan_tech | water_standard |
| --- | --- | --- | --- | --- |
| fire_artillery_tech | 1/3 [6.1, 79.2] (distinct 3) | 0/1 [0.0, 79.3] (distinct 1) | 2/2 [34.2, 100.0] (distinct 2) | 1/1 [20.7, 100.0] (distinct 1) |
| fire_pressure | 0/2 [0.0, 65.8] (distinct 2) | 0/2 [0.0, 65.8] (distinct 2) | 1/2 [9.5, 90.5] (distinct 2) | 0/2 [0.0, 65.8] (distinct 2) |
| fire_standard | 1/2 [9.5, 90.5] (distinct 2) | 0/1 [0.0, 79.3] (distinct 1) | 1/4 [4.6, 69.9] (distinct 4) | 2/2 [34.2, 100.0] (distinct 2) |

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
| fire | fire_artillery_tech | 7 | 0.292 | 0 | 0 | 0 | 7 | 4 |
| fire | fire_pressure | 8 | 0.333 | 0 | 0 | 0 | 8 | 1 |
| fire | fire_standard | 9 | 0.375 | 0 | 0 | 0 | 9 | 4 |
| water | water_fast_expand | 7 | 0.292 | 0 | 0 | 0 | 7 | 5 |
| water | water_grasper_pressure | 4 | 0.167 | 0 | 0 | 0 | 4 | 4 |
| water | water_leviathan_tech | 8 | 0.333 | 0 | 0 | 0 | 8 | 4 |
| water | water_standard | 5 | 0.208 | 0 | 0 | 0 | 5 | 2 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | fire.brazier | 24 | 24 | 1.000 |
| fire | fire.ember_slinger | 24 | 24 | 1.000 |
| fire | fire.magma_crucible | 7 | 24 | 0.292 |
| fire | fire.magma_mortar | 7 | 24 | 0.292 |
| fire | fire.obsidian_gate | 0 | 24 | 0.000 |
| fire | fire.obsidian_wall | 0 | 24 | 0.000 |
| fire | fire.plasma_forge | 24 | 24 | 1.000 |
| fire | fire.pyroclast | 0 | 24 | 0.000 |
| fire | fire.skyburner | 24 | 24 | 1.000 |
| fire | fire.slag_pit | 24 | 24 | 1.000 |
| fire | fire.slagfist | 24 | 24 | 1.000 |
| fire | fire.vent_stack | 24 | 24 | 1.000 |
| fire | fire.magma_mortar_plans | 7 | 24 | 0.292 |
| fire | fire.pyroclast_plans | 1 | 24 | 0.042 |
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
| water | drench | 0 | 24 | 0.000 |
| fire | splash | 24 | 24 | 1.000 |
| water | splash | 24 | 24 | 1.000 |
| water | shield_dome | 24 | 24 | 1.000 |
| water | anti_air_on_water | 0 | 24 | 0.000 |
| water | flood_source | 24 | 24 | 1.000 |
| fire | wall | 0 | 24 | 0.000 |
| water | wall | 0 | 24 | 0.000 |
| fire | gate | 0 | 24 | 0.000 |
| water | gate | 0 | 24 | 0.000 |
| fire | static_defence | 24 | 24 | 1.000 |
| water | static_defence | 24 | 24 | 1.000 |
| fire | expansion | 24 | 24 | 1.000 |
| water | expansion | 24 | 24 | 1.000 |
| fire | rare | 24 | 24 | 1.000 |
| water | rare | 24 | 24 | 1.000 |
| fire | hq_move | 20 | 24 | 0.833 |
| water | hq_move | 22 | 24 | 0.917 |
| fire | hq_last_stand | 0 | 24 | 0.000 |
| water | hq_last_stand | 0 | 24 | 0.000 |
| fire | core_capture | 24 | 24 | 1.000 |
| water | core_capture | 24 | 24 | 1.000 |
| fire | cycle_pick | 7 | 24 | 0.292 |
| water | cycle_pick | 12 | 24 | 0.500 |
| fire | scorching | 24 | 24 | 1.000 |
| fire | burnout | 24 | 24 | 1.000 |
| fire | burnout_doused | 24 | 24 | 1.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| fire | 300 | 24 | 625 | 195 |
| fire | 600 | 12 | 100 | 370 |
| fire | 900 | 0 | - | - |
| water | 300 | 24 | 185 | 210 |
| water | 600 | 12 | 80 | 285 |
| water | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 24 | 13.5 | 1 | 114.5 | 17 | 382.5 | 625 | 1892.5 |
| water cross | 24 | 9 | 0.5 | 108 | 6.5 | 223.5 | 187.5 | 1730 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| fire cross | 24 | 16 | 415 | 5 | 1 |
| water cross | 24 | 19 | 415 | 2 | 0 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 180 | 24 | 2 | 680 | 1162.5 | 12 | 1 | 33.5 |
| fire cross | 300 | 24 | 5 | 1700 | 1892.5 | 30 | 2 | 52.5 |
| fire cross | 450 | 24 | 7 | 2380 | 2057.5 | 51.5 | 3 | 72.5 |
| water cross | 180 | 24 | 3 | 1191 | 1217.5 | 7 | 2 | 63.5 |
| water cross | 300 | 24 | 7 | 2523 | 1730 | 25.5 | 4 | 87 |
| water cross | 450 | 24 | 11 | 3855 | 1932.5 | 33 | 5 | 118 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 18 of 58 items below 0.100: fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.042, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.ink_lobber 0.000, water/water.tidecaller 0.000, water/water.ink_lobber_plans 0.000, water/wave 0.000, water/drench 0.000, water/anti_air_on_water 0.000, fire/wall 0.000, water/wall 0.000, fire/gate 0.000, water/gate 0.000, fire/hq_last_stand 0.000, water/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.708 correct=543 decided=767 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: fire@300s common=625 rare=195, fire@600s common=100 rare=370, water@300s common=185 rare=210, water@600s common=80 rare=285
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
