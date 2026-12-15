<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 10f15e2908c29393; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | fire | skai |
| --- | --- | --- |
| fire | seat - | 0/24 [0.0, 13.8] (distinct 24) |
| skai | 24/24 [86.2, 100.0] (distinct 24) | seat - |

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
| fire_artillery_tech | - | 0/5 [0.0, 43.4] (distinct 5) | 0/2 [0.0, 65.8] (distinct 2) | - |
| fire_pressure | 0/2 [0.0, 65.8] (distinct 2) | 0/4 [0.0, 49.0] (distinct 4) | 0/2 [0.0, 65.8] (distinct 2) | 0/2 [0.0, 65.8] (distinct 2) |
| fire_standard | 0/1 [0.0, 79.3] (distinct 1) | 0/3 [0.0, 56.2] (distinct 3) | 0/3 [0.0, 56.2] (distinct 3) | - |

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
| fire | fire_artillery_tech | 7 | 0.292 | 0 | 0 | 0 | 7 | 0 |
| fire | fire_pressure | 10 | 0.417 | 0 | 0 | 0 | 10 | 0 |
| fire | fire_standard | 7 | 0.292 | 0 | 0 | 0 | 7 | 0 |
| skai | skai_air | 3 | 0.125 | 0 | 0 | 0 | 3 | 3 |
| skai | skai_fast_expand | 12 | 0.500 | 0 | 0 | 0 | 12 | 12 |
| skai | skai_standard | 7 | 0.292 | 0 | 0 | 0 | 7 | 7 |
| skai | skai_windrunner_pressure | 2 | 0.083 | 0 | 0 | 0 | 2 | 2 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | fire.brazier | 24 | 24 | 1.000 |
| fire | fire.ember_slinger | 24 | 24 | 1.000 |
| fire | fire.magma_crucible | 7 | 24 | 0.292 |
| fire | fire.magma_mortar | 5 | 24 | 0.208 |
| fire | fire.obsidian_gate | 0 | 24 | 0.000 |
| fire | fire.obsidian_wall | 0 | 24 | 0.000 |
| fire | fire.plasma_forge | 24 | 24 | 1.000 |
| fire | fire.pyroclast | 0 | 24 | 0.000 |
| fire | fire.skyburner | 24 | 24 | 1.000 |
| fire | fire.slag_pit | 24 | 24 | 1.000 |
| fire | fire.slagfist | 24 | 24 | 1.000 |
| fire | fire.vent_stack | 24 | 24 | 1.000 |
| fire | fire.magma_mortar_plans | 7 | 24 | 0.292 |
| fire | fire.pyroclast_plans | 0 | 24 | 0.000 |
| skai | skai.perch_depot | 24 | 24 | 1.000 |
| skai | skai.perch_tower | 24 | 24 | 1.000 |
| skai | skai.roc_rider | 24 | 24 | 1.000 |
| skai | skai.roost | 24 | 24 | 1.000 |
| skai | skai.storm_spire | 23 | 24 | 0.958 |
| skai | skai.stormcaller | 10 | 24 | 0.417 |
| skai | skai.talon_archer | 24 | 24 | 1.000 |
| skai | skai.thunderhead | 11 | 24 | 0.458 |
| skai | skai.wind_baffle | 0 | 24 | 0.000 |
| skai | skai.wind_gate | 0 | 24 | 0.000 |
| skai | skai.windrunner | 24 | 24 | 1.000 |
| skai | skai.windspire | 24 | 24 | 1.000 |
| skai | skai.stormcaller_plans | 21 | 24 | 0.875 |
| skai | skai.thunderhead_plans | 22 | 24 | 0.917 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | splash | 24 | 24 | 1.000 |
| skai | splash | 8 | 24 | 0.333 |
| skai | momentum | 24 | 24 | 1.000 |
| fire | wall | 0 | 24 | 0.000 |
| skai | wall | 0 | 24 | 0.000 |
| fire | gate | 0 | 24 | 0.000 |
| skai | gate | 0 | 24 | 0.000 |
| fire | static_defence | 24 | 24 | 1.000 |
| skai | static_defence | 24 | 24 | 1.000 |
| fire | expansion | 24 | 24 | 1.000 |
| skai | expansion | 24 | 24 | 1.000 |
| fire | rare | 24 | 24 | 1.000 |
| skai | rare | 24 | 24 | 1.000 |
| fire | hq_move | 9 | 24 | 0.375 |
| skai | hq_move | 24 | 24 | 1.000 |
| fire | hq_last_stand | 0 | 24 | 0.000 |
| skai | hq_last_stand | 0 | 24 | 0.000 |
| fire | core_capture | 24 | 24 | 1.000 |
| skai | core_capture | 24 | 24 | 1.000 |
| fire | cycle_pick | 5 | 24 | 0.208 |
| skai | cycle_pick | 17 | 24 | 0.708 |
| fire | scorching | 24 | 24 | 1.000 |
| fire | burnout | 24 | 24 | 1.000 |
| fire | burnout_doused | 0 | 24 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| fire | 300 | 24 | 125 | 180 |
| fire | 600 | 9 | 60 | 215 |
| fire | 900 | 0 | - | - |
| skai | 300 | 24 | 225 | 205 |
| skai | 600 | 9 | 140 | 425 |
| skai | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 24 | 32.5 | 9.5 | 104.5 | 5.5 | 201 | 140 | 1705 |
| skai cross | 24 | 2.5 | 1 | 18.5 | 0 | 363 | 230 | 1762.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| fire cross | 24 | 24 | 344 | 7.5 | 3 |
| skai cross | 24 | 3 | 367 | 2 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire cross | 180 | 24 | 2 | 680 | 1342.5 | 10 | 1 | 30 |
| fire cross | 300 | 24 | 5 | 1700 | 1705 | 18 | 2 | 60 |
| fire cross | 450 | 22 | 7 | 2380 | 1722.5 | 27.5 | 3 | 76 |
| skai cross | 180 | 24 | 3 | 900 | 1345 | 14 | 2 | 38.5 |
| skai cross | 300 | 24 | 7 | 2100 | 1762.5 | 31 | 3 | 71 |
| skai cross | 450 | 22 | 12 | 3600 | 2225 | 55 | 5 | 91 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 13 of 52 items below 0.100: fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.000, skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, fire/wall 0.000, skai/wall 0.000, fire/gate 0.000, skai/gate 0.000, fire/hq_last_stand 0.000, skai/hq_last_stand 0.000, fire/burnout_doused 0.000
    CHECK balance_predictor FAIL accuracy=0.708 correct=543 decided=767 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: fire@300s common=125 rare=180, fire@600s common=60 rare=215, skai@300s common=225 rare=205, skai@600s common=140 rare=425
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
