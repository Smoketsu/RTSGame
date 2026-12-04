<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 20261211, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest aa736c526c85b0f0; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | fire |
| --- | --- | --- |
| earth | seat - | 16/72 [14.2, 33.1] (distinct 72) |
| fire | 56/72 [66.9, 85.8] (distinct 72) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_guardian_line | earth_siege | earth_standard |
| --- | --- | --- | --- |
| earth_guardian_line | - | - | - |
| earth_siege | - | - | - |
| earth_standard | - | - | - |

### earth (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| earth_guardian_line | 4/7 [25.0, 84.2] (distinct 7) | 0/7 [0.0, 35.4] (distinct 7) | 1/8 [2.2, 47.1] (distinct 8) |
| earth_siege | 3/8 [13.7, 69.4] (distinct 8) | 0/7 [0.0, 35.4] (distinct 7) | 1/13 [1.4, 33.3] (distinct 13) |
| earth_standard | 6/8 [40.9, 92.9] (distinct 8) | 0/8 [0.0, 32.4] (distinct 8) | 1/6 [3.0, 56.4] (distinct 6) |

### fire (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| fire_artillery_tech | - | - | - |
| fire_pressure | - | - | - |
| fire_standard | - | - | - |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth | earth_guardian_line | 22 | 0.306 | 0 | 0 | 0 | 22 | 5 |
| earth | earth_siege | 28 | 0.389 | 0 | 0 | 0 | 28 | 4 |
| earth | earth_standard | 22 | 0.306 | 0 | 0 | 0 | 22 | 7 |
| fire | fire_artillery_tech | 23 | 0.319 | 0 | 0 | 0 | 23 | 10 |
| fire | fire_pressure | 22 | 0.306 | 0 | 0 | 0 | 22 | 22 |
| fire | fire_standard | 27 | 0.375 | 0 | 0 | 0 | 27 | 24 |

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
| earth | earth.siege_beast | 14 | 72 | 0.194 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 72 | 72 | 1.000 |
| earth | earth.siege_beast_plans | 28 | 72 | 0.389 |
| fire | fire.brazier | 72 | 72 | 1.000 |
| fire | fire.ember_slinger | 72 | 72 | 1.000 |
| fire | fire.magma_crucible | 23 | 72 | 0.319 |
| fire | fire.magma_mortar | 23 | 72 | 0.319 |
| fire | fire.obsidian_gate | 0 | 72 | 0.000 |
| fire | fire.obsidian_wall | 0 | 72 | 0.000 |
| fire | fire.plasma_forge | 72 | 72 | 1.000 |
| fire | fire.pyroclast | 0 | 72 | 0.000 |
| fire | fire.skyburner | 72 | 72 | 1.000 |
| fire | fire.slag_pit | 72 | 72 | 1.000 |
| fire | fire.slagfist | 72 | 72 | 1.000 |
| fire | fire.vent_stack | 72 | 72 | 1.000 |
| fire | fire.magma_mortar_plans | 23 | 72 | 0.319 |
| fire | fire.pyroclast_plans | 0 | 72 | 0.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | splash | 12 | 72 | 0.167 |
| fire | splash | 72 | 72 | 1.000 |
| earth | shield_dome | 72 | 72 | 1.000 |
| earth | wall | 0 | 72 | 0.000 |
| fire | wall | 0 | 72 | 0.000 |
| earth | gate | 0 | 72 | 0.000 |
| fire | gate | 0 | 72 | 0.000 |
| earth | static_defence | 72 | 72 | 1.000 |
| fire | static_defence | 72 | 72 | 1.000 |
| earth | expansion | 72 | 72 | 1.000 |
| fire | expansion | 72 | 72 | 1.000 |
| earth | rare | 72 | 72 | 1.000 |
| fire | rare | 72 | 72 | 1.000 |
| earth | hq_move | 55 | 72 | 0.764 |
| fire | hq_move | 72 | 72 | 1.000 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| fire | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| fire | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 30 | 72 | 0.417 |
| fire | cycle_pick | 43 | 72 | 0.597 |
| earth | raise_ground | 72 | 72 | 1.000 |
| earth | recast | 0 | 72 | 0.000 |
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
| earth | 300 | 72 | 280 | 155 |
| earth | 600 | 31 | 65 | 190 |
| earth | 900 | 1 | 30 | 235 |
| fire | 300 | 72 | 710 | 190 |
| fire | 600 | 31 | 1055 | 350 |
| fire | 900 | 1 | 925 | 1025 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 23.5 | 6 | 107 | 6.5 | 243 | 285 | 1710 |
| fire cross | 72 | 7 | 1 | 41.5 | 5 | 869 | 720 | 1865 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 66 | 351 | 5 | 2 |
| fire cross | 72 | 34 | 441.5 | 4 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1270 | 10 | 1 | 32 |
| earth cross | 300 | 72 | 4 | 1360 | 1710 | 24 | 2 | 49 |
| earth cross | 450 | 72 | 7 | 2380 | 1820 | 34 | 3 | 75 |
| fire cross | 180 | 72 | 2 | 680 | 1305 | 14 | 1 | 31 |
| fire cross | 300 | 72 | 5 | 1700 | 1865 | 38 | 2 | 55 |
| fire cross | 450 | 72 | 8 | 2720 | 2252.5 | 65 | 3 | 70.5 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 14 of 54 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.000, earth/wall 0.000, fire/wall 0.000, earth/gate 0.000, fire/gate 0.000, earth/hq_last_stand 0.000, fire/hq_last_stand 0.000, earth/recast 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=280 rare=155, earth@600s common=65 rare=190, earth@900s common=30 rare=235, fire@300s common=710 rare=190, fire@600s common=1055 rare=350, fire@900s common=925 rare=1025
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
