<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 7701042219, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 194e5eb8e8564b47; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | fire | water |
| --- | --- | --- |
| fire | seat - | 67/72 [84.8, 97.0] (distinct 72) |
| water | 5/72 [3.0, 15.2] (distinct 72) | seat - |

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
| fire_artillery_tech | 6/6 [61.0, 100.0] (distinct 6) | 3/5 [23.1, 88.2] (distinct 5) | 4/7 [25.0, 84.2] (distinct 7) | 5/5 [56.6, 100.0] (distinct 5) |
| fire_pressure | 5/5 [56.6, 100.0] (distinct 5) | 4/4 [51.0, 100.0] (distinct 4) | 8/8 [67.6, 100.0] (distinct 8) | 6/6 [61.0, 100.0] (distinct 6) |
| fire_standard | 7/7 [64.6, 100.0] (distinct 7) | 5/5 [56.6, 100.0] (distinct 5) | 9/9 [70.1, 100.0] (distinct 9) | 5/5 [56.6, 100.0] (distinct 5) |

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
| fire | fire_artillery_tech | 23 | 0.319 | 0 | 0 | 0 | 23 | 18 |
| fire | fire_pressure | 23 | 0.319 | 0 | 0 | 0 | 23 | 23 |
| fire | fire_standard | 26 | 0.361 | 0 | 0 | 0 | 26 | 26 |
| water | water_fast_expand | 18 | 0.250 | 0 | 0 | 0 | 18 | 0 |
| water | water_grasper_pressure | 14 | 0.194 | 0 | 0 | 0 | 14 | 2 |
| water | water_leviathan_tech | 24 | 0.333 | 0 | 0 | 0 | 24 | 3 |
| water | water_standard | 16 | 0.222 | 0 | 0 | 0 | 16 | 0 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | fire.brazier | 72 | 72 | 1.000 |
| fire | fire.ember_slinger | 72 | 72 | 1.000 |
| fire | fire.magma_crucible | 24 | 72 | 0.333 |
| fire | fire.magma_mortar | 23 | 72 | 0.319 |
| fire | fire.obsidian_gate | 0 | 72 | 0.000 |
| fire | fire.obsidian_wall | 0 | 72 | 0.000 |
| fire | fire.plasma_forge | 72 | 72 | 1.000 |
| fire | fire.pyroclast | 1 | 72 | 0.014 |
| fire | fire.skyburner | 72 | 72 | 1.000 |
| fire | fire.slag_pit | 72 | 72 | 1.000 |
| fire | fire.slagfist | 72 | 72 | 1.000 |
| fire | fire.vent_stack | 72 | 72 | 1.000 |
| fire | fire.magma_mortar_plans | 23 | 72 | 0.319 |
| fire | fire.pyroclast_plans | 7 | 72 | 0.097 |
| water | water.coral_gate | 0 | 72 | 0.000 |
| water | water.coral_turret | 72 | 72 | 1.000 |
| water | water.coral_wall | 0 | 72 | 0.000 |
| water | water.grasper | 72 | 72 | 1.000 |
| water | water.ink_lobber | 58 | 72 | 0.806 |
| water | water.leviathan | 56 | 72 | 0.778 |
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
| fire | splash | 72 | 72 | 1.000 |
| water | splash | 69 | 72 | 0.958 |
| water | shield_dome | 72 | 72 | 1.000 |
| water | anti_air_on_water | 0 | 72 | 0.000 |
| water | flood_source | 72 | 72 | 1.000 |
| fire | wall | 0 | 72 | 0.000 |
| water | wall | 0 | 72 | 0.000 |
| fire | gate | 0 | 72 | 0.000 |
| water | gate | 0 | 72 | 0.000 |
| fire | static_defence | 72 | 72 | 1.000 |
| water | static_defence | 72 | 72 | 1.000 |
| fire | expansion | 72 | 72 | 1.000 |
| water | expansion | 72 | 72 | 1.000 |
| fire | rare | 72 | 72 | 1.000 |
| water | rare | 72 | 72 | 1.000 |
| fire | hq_move | 71 | 72 | 0.986 |
| water | hq_move | 64 | 72 | 0.889 |
| fire | hq_last_stand | 0 | 72 | 0.000 |
| water | hq_last_stand | 0 | 72 | 0.000 |
| fire | core_capture | 72 | 72 | 1.000 |
| water | core_capture | 72 | 72 | 1.000 |
| fire | cycle_pick | 43 | 72 | 0.597 |
| water | cycle_pick | 36 | 72 | 0.500 |
| fire | scorching | 72 | 72 | 1.000 |
| fire | burnout | 72 | 72 | 1.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| fire | 300 | 72 | 505 | 195 |
| fire | 600 | 27 | 95 | 450 |
| fire | 900 | 3 | 70 | 380 |
| water | 300 | 72 | 115 | 125 |
| water | 600 | 27 | 60 | 260 |
| water | 900 | 3 | 40 | 595 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 72 | 9.5 | 1 | 75.5 | 7 | 563.5 | 507.5 | 1920 |
| water cross | 72 | 20 | 3 | 91.5 | 8 | 173 | 120 | 1740 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| fire cross | 72 | 34 | 390 | 6 | 1 |
| water cross | 72 | 68 | 392.5 | 3.5 | 2 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 180 | 72 | 2 | 680 | 1370 | 12 | 1 | 29 |
| fire cross | 300 | 72 | 5 | 1700 | 1920 | 33 | 2 | 58 |
| fire cross | 450 | 72 | 8 | 2720 | 2145 | 64 | 3 | 72 |
| water cross | 180 | 72 | 3 | 1191 | 1330 | 11 | 2 | 59.5 |
| water cross | 300 | 72 | 7 | 2523 | 1740 | 28 | 3.5 | 86 |
| water cross | 450 | 72 | 10 | 3522 | 1940 | 29 | 5 | 109 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 16 of 57 items below 0.100: fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.014, fire/fire.pyroclast_plans 0.097, water/water.coral_gate 0.000, water/water.coral_wall 0.000, water/water.tidecaller 0.000, water/wave 0.000, water/drench 0.000, water/anti_air_on_water 0.000, fire/wall 0.000, water/wall 0.000, fire/gate 0.000, water/gate 0.000, fire/hq_last_stand 0.000, water/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: fire@300s common=505 rare=195, fire@600s common=95 rare=450, fire@900s common=70 rare=380, water@600s common=60 rare=260, water@900s common=40 rare=595
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
