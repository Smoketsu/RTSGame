<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 7701042219, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 194e5eb8e8564b47; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | fire | skai |
| --- | --- | --- |
| fire | seat - | 9/72 [6.7, 22.1] (distinct 72) |
| skai | 63/72 [77.9, 93.3] (distinct 72) | seat - |

## Opening matrix

### fire (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| fire_artillery_tech | - | - | - |
| fire_pressure | - | - | - |
| fire_standard | - | - | - |

### fire (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| fire_artillery_tech | 2/6 [9.7, 70.0] (distinct 6) | 0/5 [0.0, 43.4] (distinct 5) | 2/8 [7.1, 59.1] (distinct 8) | 0/4 [0.0, 49.0] (distinct 4) |
| fire_pressure | 1/4 [4.6, 69.9] (distinct 4) | 0/4 [0.0, 49.0] (distinct 4) | 1/2 [9.5, 90.5] (distinct 2) | 0/3 [0.0, 56.2] (distinct 3) |
| fire_standard | 3/5 [23.1, 88.2] (distinct 5) | 0/7 [0.0, 35.4] (distinct 7) | 0/15 [0.0, 20.4] (distinct 15) | 0/9 [0.0, 29.9] (distinct 9) |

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
| fire | fire_artillery_tech | 23 | 0.319 | 0 | 0 | 0 | 23 | 4 |
| fire | fire_pressure | 13 | 0.181 | 0 | 0 | 0 | 13 | 2 |
| fire | fire_standard | 36 | 0.500 | 0 | 0 | 0 | 36 | 3 |
| skai | skai_air | 15 | 0.208 | 0 | 0 | 0 | 15 | 9 |
| skai | skai_fast_expand | 16 | 0.222 | 0 | 0 | 0 | 16 | 16 |
| skai | skai_standard | 25 | 0.347 | 0 | 0 | 0 | 25 | 22 |
| skai | skai_windrunner_pressure | 16 | 0.222 | 0 | 0 | 0 | 16 | 16 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | fire.brazier | 72 | 72 | 1.000 |
| fire | fire.ember_slinger | 72 | 72 | 1.000 |
| fire | fire.magma_crucible | 23 | 72 | 0.319 |
| fire | fire.magma_mortar | 18 | 72 | 0.250 |
| fire | fire.obsidian_gate | 0 | 72 | 0.000 |
| fire | fire.obsidian_wall | 0 | 72 | 0.000 |
| fire | fire.plasma_forge | 72 | 72 | 1.000 |
| fire | fire.pyroclast | 0 | 72 | 0.000 |
| fire | fire.skyburner | 70 | 72 | 0.972 |
| fire | fire.slag_pit | 72 | 72 | 1.000 |
| fire | fire.slagfist | 72 | 72 | 1.000 |
| fire | fire.vent_stack | 72 | 72 | 1.000 |
| fire | fire.magma_mortar_plans | 22 | 72 | 0.306 |
| fire | fire.pyroclast_plans | 1 | 72 | 0.014 |
| skai | skai.perch_depot | 72 | 72 | 1.000 |
| skai | skai.perch_tower | 72 | 72 | 1.000 |
| skai | skai.roc_rider | 72 | 72 | 1.000 |
| skai | skai.roost | 72 | 72 | 1.000 |
| skai | skai.storm_spire | 71 | 72 | 0.986 |
| skai | skai.stormcaller | 26 | 72 | 0.361 |
| skai | skai.talon_archer | 72 | 72 | 1.000 |
| skai | skai.thunderhead | 33 | 72 | 0.458 |
| skai | skai.wind_baffle | 0 | 72 | 0.000 |
| skai | skai.wind_gate | 0 | 72 | 0.000 |
| skai | skai.windrunner | 72 | 72 | 1.000 |
| skai | skai.windspire | 72 | 72 | 1.000 |
| skai | skai.stormcaller_plans | 67 | 72 | 0.931 |
| skai | skai.thunderhead_plans | 66 | 72 | 0.917 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | splash | 72 | 72 | 1.000 |
| skai | splash | 36 | 72 | 0.500 |
| skai | momentum | 72 | 72 | 1.000 |
| fire | wall | 0 | 72 | 0.000 |
| skai | wall | 0 | 72 | 0.000 |
| fire | gate | 0 | 72 | 0.000 |
| skai | gate | 0 | 72 | 0.000 |
| fire | static_defence | 72 | 72 | 1.000 |
| skai | static_defence | 72 | 72 | 1.000 |
| fire | expansion | 72 | 72 | 1.000 |
| skai | expansion | 72 | 72 | 1.000 |
| fire | rare | 72 | 72 | 1.000 |
| skai | rare | 72 | 72 | 1.000 |
| fire | hq_move | 37 | 72 | 0.514 |
| skai | hq_move | 72 | 72 | 1.000 |
| fire | hq_last_stand | 0 | 72 | 0.000 |
| skai | hq_last_stand | 0 | 72 | 0.000 |
| fire | core_capture | 72 | 72 | 1.000 |
| skai | core_capture | 72 | 72 | 1.000 |
| fire | cycle_pick | 9 | 72 | 0.125 |
| skai | cycle_pick | 36 | 72 | 0.500 |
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
| fire | 300 | 72 | 190 | 185 |
| fire | 600 | 31 | 65 | 230 |
| fire | 900 | 1 | 60 | 180 |
| skai | 300 | 72 | 225 | 160 |
| skai | 600 | 31 | 120 | 360 |
| skai | 900 | 1 | 0 | 355 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 72 | 27 | 10 | 108.5 | 6 | 201 | 192.5 | 1712.5 |
| skai cross | 72 | 2 | 1 | 26 | 0 | 376 | 230 | 1785 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| fire cross | 72 | 67 | 343 | 9 | 4 |
| skai cross | 72 | 21 | 402 | 2 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 180 | 72 | 2 | 680 | 1350 | 12 | 1 | 30 |
| fire cross | 300 | 72 | 5 | 1700 | 1712.5 | 22 | 2 | 60 |
| fire cross | 450 | 67 | 6 | 2040 | 1680 | 32 | 3 | 73 |
| skai cross | 180 | 72 | 4 | 1050 | 1305 | 12 | 2 | 45.5 |
| skai cross | 300 | 72 | 7 | 2100 | 1785 | 29 | 3 | 70 |
| skai cross | 450 | 67 | 11 | 3300 | 2165 | 52 | 5 | 95 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 12 of 51 items below 0.100: fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.014, skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, fire/wall 0.000, skai/wall 0.000, fire/gate 0.000, skai/gate 0.000, fire/hq_last_stand 0.000, skai/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: fire@300s common=190 rare=185, fire@600s common=65 rare=230, fire@900s common=60 rare=180, skai@300s common=225 rare=160, skai@600s common=120 rare=360, skai@900s common=0 rare=355
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
