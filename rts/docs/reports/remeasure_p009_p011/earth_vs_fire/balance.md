<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 7701042219, 72 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 194e5eb8e8564b47; 72 games, 72 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | fire |
| --- | --- | --- |
| earth | seat - | 37/72 [40.1, 62.6] (distinct 72) |
| fire | 35/72 [37.4, 59.9] (distinct 72) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_siege | earth_standard |
| --- | --- | --- |
| earth_siege | - | - |
| earth_standard | - | - |

### earth (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| earth_siege | 2/3 [20.8, 93.9] (distinct 3) | 0/5 [0.0, 43.4] (distinct 5) | 1/11 [1.6, 37.7] (distinct 11) |
| earth_standard | 10/15 [41.7, 84.8] (distinct 15) | 12/18 [43.7, 83.7] (distinct 18) | 12/20 [38.7, 78.1] (distinct 20) |

### fire (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| fire_artillery_tech | - | - | - |
| fire_pressure | - | - | - |
| fire_standard | - | - | - |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth | earth_siege | 19 | 0.264 | 0 | 0 | 0 | 19 | 3 |
| earth | earth_standard | 53 | 0.736 | 0 | 0 | 0 | 53 | 34 |
| fire | fire_artillery_tech | 18 | 0.250 | 0 | 0 | 0 | 18 | 6 |
| fire | fire_pressure | 23 | 0.319 | 0 | 0 | 0 | 23 | 11 |
| fire | fire_standard | 31 | 0.431 | 0 | 0 | 0 | 31 | 18 |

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
| earth | earth.siege_beast | 12 | 72 | 0.167 |
| earth | earth.stone_gate | 0 | 72 | 0.000 |
| earth | earth.stone_wall | 0 | 72 | 0.000 |
| earth | earth.guardian_plans | 72 | 72 | 1.000 |
| earth | earth.siege_beast_plans | 19 | 72 | 0.264 |
| fire | fire.brazier | 72 | 72 | 1.000 |
| fire | fire.ember_slinger | 72 | 72 | 1.000 |
| fire | fire.magma_crucible | 18 | 72 | 0.250 |
| fire | fire.magma_mortar | 18 | 72 | 0.250 |
| fire | fire.obsidian_gate | 0 | 72 | 0.000 |
| fire | fire.obsidian_wall | 0 | 72 | 0.000 |
| fire | fire.plasma_forge | 72 | 72 | 1.000 |
| fire | fire.pyroclast | 0 | 72 | 0.000 |
| fire | fire.skyburner | 72 | 72 | 1.000 |
| fire | fire.slag_pit | 72 | 72 | 1.000 |
| fire | fire.slagfist | 72 | 72 | 1.000 |
| fire | fire.vent_stack | 72 | 72 | 1.000 |
| fire | fire.magma_mortar_plans | 18 | 72 | 0.250 |
| fire | fire.pyroclast_plans | 0 | 72 | 0.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | splash | 8 | 72 | 0.111 |
| fire | splash | 72 | 72 | 1.000 |
| earth | shield_dome | 68 | 72 | 0.944 |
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
| earth | hq_move | 64 | 72 | 0.889 |
| fire | hq_move | 69 | 72 | 0.958 |
| earth | hq_last_stand | 0 | 72 | 0.000 |
| fire | hq_last_stand | 0 | 72 | 0.000 |
| earth | core_capture | 72 | 72 | 1.000 |
| fire | core_capture | 72 | 72 | 1.000 |
| earth | cycle_pick | 41 | 72 | 0.569 |
| fire | cycle_pick | 41 | 72 | 0.569 |
| earth | raise_ground | 66 | 72 | 0.917 |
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
| earth | 300 | 72 | 385 | 205 |
| earth | 600 | 32 | 75 | 150 |
| earth | 900 | 5 | 50 | 320 |
| fire | 300 | 72 | 670 | 215 |
| fire | 600 | 32 | 65 | 190 |
| fire | 900 | 5 | 30 | 350 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 16 | 3 | 79.5 | 11 | 252 | 390 | 1745 |
| fire cross | 72 | 12.5 | 2 | 78.5 | 15.5 | 518 | 672.5 | 1785 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 72 | 63 | 397 | 5 | 1 |
| fire cross | 72 | 59 | 383 | 5 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 72 | 2 | 680 | 1270 | 12 | 1 | 32 |
| earth cross | 300 | 72 | 5 | 1700 | 1745 | 29 | 2 | 57 |
| earth cross | 450 | 71 | 7 | 2380 | 1945 | 44 | 3 | 73 |
| fire cross | 180 | 72 | 2 | 680 | 1275 | 14 | 1 | 32 |
| fire cross | 300 | 72 | 5 | 1700 | 1785 | 36 | 2 | 57 |
| fire cross | 450 | 71 | 8 | 2720 | 1980 | 56 | 3 | 80 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 14 of 54 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.000, earth/wall 0.000, fire/wall 0.000, earth/gate 0.000, fire/gate 0.000, earth/hq_last_stand 0.000, fire/hq_last_stand 0.000, earth/recast 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=385 rare=205, earth@900s common=50 rare=320, fire@300s common=670 rare=215, fire@600s common=65 rare=190, fire@900s common=30 rare=350
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
